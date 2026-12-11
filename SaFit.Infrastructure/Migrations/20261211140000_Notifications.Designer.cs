using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SaFit.Infrastructure.Persistence;

#nullable disable

namespace SaFit.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261211140000_Notifications")]
public partial class Notifications
{
}
