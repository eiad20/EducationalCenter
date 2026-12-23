using System.Data;
using EducationalCenter.Core.Entities;
using EducationalCenter.Core.Interfaces;
using EducationalCenter.Core.Enums;
using EducationalCenter.Shared.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EducationalCenter.Infrastructure.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IUnitOfWork _unitOfWork;

    public EnrollmentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> EnrollStudentAsync(int studentId, int classId, CancellationToken cancellationToken = default)
    {
        var student = await _unitOfWork.Students.GetByIdAsync(studentId, cancellationToken);
        if (student == null)
            throw new NotFoundException($"Student with ID {studentId} not found.");

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            // Lock the target Class row (UPDLOCK, HOLDLOCK) for the transaction's lifetime
            // so simultaneous enrollments for the same class are serialized cleanly without deadlocks.
            var targetClass = await _unitOfWork.GetClassForUpdateAsync(classId, ct);
            if (targetClass == null)
                throw new NotFoundException($"Class with ID {classId} not found.");

            var classEnrollments = await _unitOfWork.Enrollments.FindAsync(e => e.ClassId == classId, ct);

            bool isAlreadyEnrolled = classEnrollments.Any(e => e.StudentId == studentId);
            if (isAlreadyEnrolled)
                throw new ConflictException("Student is already enrolled in this class.");

            int activeEnrollmentsCount = classEnrollments.Count(e => e.Status == EnrollmentStatus.Active);
            if (activeEnrollmentsCount >= targetClass.Capacity)
                throw new BadRequestException("The class has reached its maximum capacity.");

            var enrollment = new Enrollment
            {
                StudentId = studentId,
                ClassId = classId,
                Status = EnrollmentStatus.Active,
                EnrollmentDate = DateTime.UtcNow
            };

            await _unitOfWork.Enrollments.AddAsync(enrollment, ct);

            try
            {
                await _unitOfWork.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("Student is already enrolled in this class.");
            }
        }, IsolationLevel.ReadCommitted, cancellationToken);

        return true;
    }
}