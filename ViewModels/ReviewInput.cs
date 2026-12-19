using System.ComponentModel.DataAnnotations;

using TP2.Models;

namespace TP2.ViewModels;

public class ReviewInput
{
    public int MovieId { get; set; }
    public int CustomerId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit Ãªtre comprise entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    [StringLength(500, ErrorMessage = "Le commentaire ne peut pas dÃ©passer 500 caractÃ¨res.")]
    public string? Comment { get; set; }

    public string? Tags { get; set; }      // saisi sous la forme "culte, twist"
    public bool Spoiler { get; set; }
}
