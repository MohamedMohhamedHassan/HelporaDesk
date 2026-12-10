namespace ServiceCore.Models;

public class CompanyMappingViewModel
{
    public List<Company> Companies { get; set; } = new();
    public List<CompanyDepartmentMappingRow> Departments { get; set; } = new();
    public List<CompanyLocationMappingRow> Locations { get; set; } = new();
    public List<CompanyUserMappingRow> Users { get; set; } = new();
    public List<CompanyProjectMappingRow> Projects { get; set; } = new();
    public List<CompanyMappingAudit> Audits { get; set; } = new();
    public CompanyMappingValidation Validation { get; set; } = new();
    public bool IsEnforcementEnabled { get; set; }
}

public class CompanyDepartmentMappingRow
{
    public int DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CurrentLocations { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ProjectCount { get; set; }
    public int? SuggestedCompanyId { get; set; }
    public string SuggestedCompany { get; set; } = "None";
    public int? CompanyId { get; set; }
    public string AssignedCompany { get; set; } = "Unassigned";
    public string Status { get; set; } = "Unassigned";
    public string Confidence { get; set; } = "None";
}

public class CompanyLocationMappingRow
{
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ProjectCount { get; set; }
    public int? SuggestedCompanyId { get; set; }
    public string SuggestedCompany { get; set; } = "None";
    public int? CompanyId { get; set; }
    public string AssignedCompany { get; set; } = "Unassigned";
    public string Status { get; set; } = "Unassigned";
    public string Confidence { get; set; } = "None";
}

public class CompanyUserMappingRow
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public List<int> CompanyIds { get; set; } = new();
    public string AssignedCompanies { get; set; } = "Unassigned";
    public string Status { get; set; } = "Unassigned";
}

public class CompanyProjectMappingRow
{
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Creator { get; set; } = string.Empty;
    public int TaskCount { get; set; }
    public int? CompanyId { get; set; }
    public string AssignedCompany { get; set; } = "Unassigned";
    public string Status { get; set; } = "Unassigned";
}

public class CompanyMappingValidation
{
    public int TotalEmployees { get; set; }
    public int MappedEmployees { get; set; }
    public int UnmappedEmployees { get; set; }
    public int TotalDepartments { get; set; }
    public int MappedDepartments { get; set; }
    public int UnmappedDepartments { get; set; }
    public int TotalLocations { get; set; }
    public int MappedLocations { get; set; }
    public int UnmappedLocations { get; set; }
    public int TotalProjects { get; set; }
    public int MappedProjects { get; set; }
    public int UnmappedProjects { get; set; }
    public int TasksAffected { get; set; }
    public List<string> Issues { get; set; } = new();
    public bool CanActivate => Issues.Count == 0;
}
