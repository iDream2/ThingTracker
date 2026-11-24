using System;
using System.Collections.Generic;

namespace DataAccessLayer.Models;

public partial class Account
{
    public string Transactionid { get; set; } = null!;

    public string Lenderid { get; set; } = null!;

    public string Borrowerid { get; set; } = null!;

    public string AvatarPublicId { get; set; } = null!;

    public string? AvatarVersion { get; set; }

    public string Objectname { get; set; } = null!;

    public string Lendername { get; set; } = null!;

    public string Borrowername { get; set; } = null!;

    public DateOnly? Dateoflending { get; set; }

    public DateOnly Returndate { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? Timeofagreement { get; set; }
}
