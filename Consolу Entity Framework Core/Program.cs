using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Order> Orders { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public string Comment { get; set; } = string.Empty;

    public int UserId { get; set; }
    public User? User { get; set; }
}

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=Shop;Trusted_Connection=True;TrustServerCertificate=True;");
    }
}

public class UserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public void AddUser(User user)
    {
        _context.Users.Add(user);
        _context.SaveChanges();
    }

    public User? GetUserWithOrdersExplicit(int id)
    {
        var user = _context.Users.FirstOrDefault(u => u.Id == id);

        if (user != null)
        {
            _context.Entry(user).Collection(u => u.Orders).Load();
        }

        return user;
    }

    public void UpdateUser(int id, string newName)
    {
        var user = _context.Users.Find(id);
        if (user != null)
        {
            user.Name = newName;
            _context.SaveChanges();
        }
    }

    public void DeleteUser(int id)
    {
        var user = _context.Users.Find(id);
        if (user != null)
        {
            _context.Users.Remove(user);
            _context.SaveChanges();
        }
    }
}

class Program
{
    static void Main()
    {
        using (var context = new AppDbContext())
        {
            // 1. Пересоздаем базу с нуля при каждом запуске, чтобы не было конфликтов уникальности
            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();

            var repo = new UserRepository(context);

            // 2. Не задаем Id вручную — EF Core сгенерирует его автоматически
            var newUser = new User { Name = "Алексей" };
            repo.AddUser(newUser);

            // 3. Создаем заказ для созданного пользователя (с Id = 1)
            context.Orders.Add(new Order { UserId = newUser.Id, OrderDate = DateTime.Now });
            context.SaveChanges();

            // 4. Проверяем Явную Загрузку (Explicit Loading)
            Console.WriteLine("--- Тестируем Явную Загрузку (Explicit Loading) ---");

            var userFromDb = repo.GetUserWithOrdersExplicit(newUser.Id);

            if (userFromDb != null)
            {
                Console.WriteLine($"Пользователь: {userFromDb.Name}");
                Console.WriteLine($"Количество заказов (подгружено явно): {userFromDb.Orders.Count}");
            }
        }
    }
}