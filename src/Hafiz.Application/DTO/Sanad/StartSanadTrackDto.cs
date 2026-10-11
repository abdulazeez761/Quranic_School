using System;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class StartSanadTrackDto
{
    [Required]
    public Guid StudentId { get; set; }

    [Required]
    public Guid ClassId { get; set; }

    [Required]
    public Guid RiwayaId { get; set; }

    [Required]
    public SanadTrackType TrackType { get; set; } = SanadTrackType.Sanad;

    [Required]
    public RecitationMode RecitationMode { get; set; } = RecitationMode.FromMemory;

    public IjazaKind? IjazaKind { get; set; }

    [Required]
    public SanadScope Scope { get; set; } = SanadScope.FullQuran;

    [Range(1, 30)]
    public int? FromJuz { get; set; }

    [Range(1, 30)]
    public int? ToJuz { get; set; }

    public Guid? IntendedChainId { get; set; }
}
