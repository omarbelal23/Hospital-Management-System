namespace Hospital.Application.Dtos;

public class DoctorDetailDTO
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Specialty { get; set; }
    public List<PatientDTO> Patients { get; set; } = new List<PatientDTO>();
}
