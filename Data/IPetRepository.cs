using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Data;

public interface IPetRepository
{
    Task<List<Pet>> ListAsync(string? busqueda = null);
    Task<Pet?> FindAsync(int id);
    Task AddAsync(Pet p);
    Task UpdateAsync(Pet p); 
}