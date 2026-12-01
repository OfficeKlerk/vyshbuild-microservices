namespace VyshBuild.Gateway.Contracts;

//сдача в том виде, в каком её отдаёт store
public record SubmissionDto(Guid Id, string FirstName, string LastName, string AssignmentId, string FileName, DateTime Timestamp);
