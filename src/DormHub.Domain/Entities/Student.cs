using DormHub.Domain.Common;

namespace DormHub.Domain.Entities;

public class Student
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string StudentCode { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }

    private Student() { }

    public Student(string studentCode, string fullName, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(studentCode))
            throw new BusinessRuleException("Student code is required.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new BusinessRuleException("Full name is required.");

        StudentCode = studentCode.Trim();
        FullName = fullName.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
    }
}
