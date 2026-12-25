namespace SpeedtestWatcher.Application.Models.Dtos;

public sealed class ServerAverageDto
{
    public int ServerId { get; set; }
    public string? ServerName { get; set; }
    public string? ServerHost { get; set; }
    public int Count { get; set; }
    public double Download { get; set; }
    public double Upload { get; set; }
    public int Ping { get; set; }
    public double? HealthyRate { get; set; }
}
