using DataAccessLayer.Models;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer
{
    public class Repository
    {

        ThingtrackerservicedbContext _context;
        public Repository(ThingtrackerservicedbContext context) {

            this._context = context;
        }

        public async Task<List<Account>>GetAllDetails()
        {
            var records = await _context.Accounts.ToListAsync();
            return records;
        }


        /////////////////////////////////////////// LENDER METHODS ////////////////////////////////////////////////////////////////////////////

        public async Task<List<Account>> GetPendingContractsForTheLender(string lenderId)
        {
            var pendingContractsForTheLender = await _context.Accounts.Where(a => a.Lenderid == lenderId && a.Status == "Pending").ToListAsync();
            return pendingContractsForTheLender;
        }




        //This is for the lender to create a Pending contract

        public async Task<bool> SetAccountData(Account account)
        {
            await _context.Accounts.AddAsync(account);
            try
            {
                await _context.SaveChangesAsync();

            }
            catch (Exception e)
            {
                Console.WriteLine("There has been an error");
                Console.WriteLine(e.Message);
                return false;
            }

            return true;
        }


        //This is for the lender to delete a contract he created
        public async Task<bool> DeleteContractByLender(string transactionId, string lenderId)
        {
            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Lenderid == lenderId);
            if (account == null)
            {
                Console.WriteLine("No such contract exists for thie lenderId");
                return false;
            }

            _context.Accounts.Remove(account);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine("Some error in deleting the contract");
                return false;
            }
            return true;
        }

       





        //////////////////////////////////////////////////////////////////////////LENDER METHODS OVER/////////////////////////////////////////////////////////



        ////////////////////////////////////////// /////////////////////////////////BORROWER METHODS///////////////////////////////////////////////////////

        //This is for the borrower to see all the contracts he has to accept
        public async Task<List<Account>> GetPendingContractsForTheBorrower(string borrowerId)
        {
            var pendingContractsForTheBorrower = await _context.Accounts.Where(a => a.Borrowerid == borrowerId && a.Status == "Pending").ToListAsync();
            return pendingContractsForTheBorrower;
        }




        //This is for the Borrower to accept the contract
        public async Task<bool> AcceptContractRepMethod(string transactionId, string borrowerId)
        {
            Console.WriteLine($"Transaction Id for Accept request - {transactionId}");
            Console.WriteLine($"Borrower Id for Accept request - {borrowerId}");

            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Borrowerid == borrowerId); //since the borrower has to accept the contract
            if (account == null)
            {
                return false;
            }

            
            account.Status = "Accepted";
            account.Timeofagreement = DateTime.Now;
            

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return false;
            }
            

            return true;
        }


        public async Task<bool> RejectContractByBorrower(string transactionId, string borrowerId)
        {
            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Borrowerid == borrowerId && a.Status == "Pending");
            if (account == null)
            {
                Console.WriteLine("No such contract exists for thie borrowerId");
                return false;
            }
            
             _context.Accounts.Remove(account);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch(Exception e)
            {
                Console.WriteLine("Some error in deleting the contract");
                return false;
            }
            return true;

        }





    }
}
