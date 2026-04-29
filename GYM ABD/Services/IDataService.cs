using GYM_ABD.Models;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace GYM_ABD.Services
{
    public interface IDataService
    {
        // Generic CRUD operations
        Task<T> GetByIdAsync<T>(Guid id) where T : class;
        Task<IEnumerable<T>> GetAllAsync<T>() where T : class;
        Task<IEnumerable<T>> GetWhereAsync<T>(Expression<Func<T, bool>> predicate) where T : class;
        Task<T> AddAsync<T>(T entity) where T : class;
        Task<T> UpdateAsync<T>(T entity) where T : class;
        Task<bool> DeleteAsync<T>(Guid id) where T : class;
        Task<int> CountAsync<T>() where T : class;
        Task<int> CountWhereAsync<T>(Expression<Func<T, bool>> predicate) where T : class;
    }
}