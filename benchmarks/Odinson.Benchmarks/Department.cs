using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// Each department knows the one above it, so all are part of cycles. Both libraries write null for the way back.
[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Department
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public Department? Parent { get; set; }

    public List<Department> Departments { get; set; } = [];
}

[JsonSourceGenerationOptions(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
[JsonSerializable(typeof(Department))]
internal sealed partial class DepartmentContext : JsonSerializerContext;

// 121 departments, five levels of three each.
internal static class SampleDepartments
{
    private const int Width = 3;
    private const int Depth = 5;

    public static Department Create()
    {
        int id = 0;
        return CreateDepartment(null, Depth);

        Department CreateDepartment(Department? parent, int depth)
        {
            var department = new Department { Id = ++id, Name = $"Department {id}", Parent = parent };
            for (int i = 0; i < Width && depth > 1; i++)
                department.Departments.Add(CreateDepartment(department, depth - 1));
            return department;
        }
    }
}
