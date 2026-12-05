using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Data;

public class EfPetRepository(RefugioDB db) : IPetRepository
{
    public async Task<List<Pet>> ListAsync(string? busqueda = null)
    {
        var q = db.Pets.AsNoTracking().Where(p => p.Activo);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            q = q.Where(p => p.Name.Contains(busqueda));
        }

        return await q.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<Pet?> FindAsync(int id) 
        => await db.Pets.FindAsync(id);

    public async Task AddAsync(Pet p)
    {
        db.Pets.Add(p);
        await db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Pet p)
        => await db.SaveChangesAsync();
}