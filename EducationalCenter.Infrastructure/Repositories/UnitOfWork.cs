using System.Data;
using EducationalCenter.Core.Entities;
using EducationalCenter.Core.Interfaces;
using EducationalCenter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EducationalCenter.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    private IStudentRepository? _students;
    private IRepository<Course>? _courses;
    private IRepository<Class>? _classes;
    private IRepository<Instructor>? _instructors;
    private IRepository<Enrollment>? _enrollments;
    private IRepository<Payment>? _payments;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IStudentRepository Students => _students ??= new StudentRepository(_context);
    public IRepository<Course> Courses => _courses ??= new Repository<Course>(_context);
    public IRepository<Class> Classes => _classes ??= new Repository<Class>(_context);
    public IRepository<Instructor> Instructors => _instructors ??= new Repository<Instructor>(_context);
    public IRepository<Enrollment> Enrollments => _enrollments ??= new Repository<Enrollment>(_context);
    public IRepository<Payment> Payments => _payments ??= new Repository<Payment>(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (!_context.Database.IsRelational())
        {
            await operation(cancellationToken);
            return;
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
            try
            {
                await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<Class?> GetClassForUpdateAsync(int classId, CancellationToken cancellationToken = default)
    {
        if (!_context.Database.IsRelational())
        {
            return await _context.Classes.FindAsync(new object[] { classId }, cancellationToken);
        }

        return await _context.Classes
            .FromSqlInterpolated($"SELECT * FROM Classes WITH (UPDLOCK, HOLDLOCK) WHERE Id = {classId}")
            .FirstOrDefaultAsync(cancellationToken);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}