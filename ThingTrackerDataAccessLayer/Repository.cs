using DataAccessLayer.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer
{
    public  class Repository
    {
        ThingtrackerauthenticationdbContext _context;

        public Repository(ThingtrackerauthenticationdbContext context)
        {
            this._context = context;
        }
        
      
        
        public async Task<bool> RegisterUser(User user)
        {
            await _context.Users.AddAsync(user);

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Exception faced: " + ex.Message);
            }

            return false;
            
        }

        public void checkDatabaseDetails()
        {
            var response = _context.Database.GetDbConnection();

            Console.WriteLine($"Server: {response.DataSource}");
            Console.WriteLine($"Database: {response.Database} ");

        }


        public async Task<User> LoginUser(User user)
        {
            var result = await _context.Users.FirstOrDefaultAsync(u => u.Email == user.Email && u.Password == user.Password);
            if(result != null)
            {
                return result;
            }

            return null;
             
        }
        //returns the entire user object
        public async Task<User> GetDetailsUsingUniqueID(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Userid == userId);
            if (user == null)
            {
                return null;
            }
            return user;
        }


        //return status wherther the borrower even exists or not
        public async Task<bool> CheckBorrower(string borrowerId)
        {
            var status = await _context.Users.AnyAsync(u => u.Userid == borrowerId);
            Console.WriteLine($"This is what the result in the repository -  {status}");
            return status;
        }
    }
}
