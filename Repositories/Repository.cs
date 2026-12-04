using Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly DbContext _db;
        private readonly DbSet<T> _dbSet;
        private readonly ILogger<Repository<T>> _logger;

        public Repository(DbContextAPI context, ILogger<Repository<T>> logger)
        {
            _db = context;
            _dbSet = _db.Set<T>();
            _logger = logger;
        }

        public void Add(T entity)
        {
            _logger.LogInformation("Adding entity of type {EntityType}", typeof(T).Name);
            _dbSet.Add(entity);
        }

        public void Update(T entity)
        {
            _logger.LogInformation("Udating entity of type {EntityType}", typeof(T).Name);
            _dbSet.Update(entity);
        }

        public void Delete(T entity)
        {
            _logger.LogInformation("Deleting entity of type {EntityType}", typeof(T).Name);
            _dbSet.Remove(entity);
        }

        public IQueryable<T> Find(Expression<Func<T, bool>> expression)
        {
            _logger.LogDebug("Finding {EntityType} with expression {Expression}", typeof(T).Name, expression);
            return _dbSet.Where(expression);
        }

        public IQueryable<T> GetAll()
        {
            _logger.LogInformation("Getting all entities of type {EntityType}", typeof(T).Name);
            return _dbSet;
        }

        public T GetById(int id)
        {
            _logger.LogInformation("Getting entity of type {EntityType} with id = {Id}", typeof(T).Name, id);
            return _dbSet.Find(id);
        }

        public void SaveChanges()
        {
            _logger.LogInformation("Saving Database of entities of type {EntityType}", typeof(T).Name);
            _db.SaveChanges();
        }
    }
}
