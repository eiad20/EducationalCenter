using System.Data;
using EducationalCenter.Core.Entities;

namespace EducationalCenter.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IStudentRepository Students { get; }
    IRepository<Course> Courses { get; }
    IRepository<Class> Classes { get; }
    IRepository<Instructor> Instructors { get; }
    IRepository<Enrollment> Enrollments { get; }
    IRepository<Payment> Payments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default);

    Task<Class?> GetClassForUpdateAsync(int classId, CancellationToken cancellationToken = default);
}