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

        /////////////////////////////////////////// GENERAL METHODS ////////////////////////////////////////////////////////////////////////////

        public async Task<List<Account>> CurrentOngoingContracts(string userID)
        {
            if(userID == null)
            {
                return null;
            }

            var listOfOngoingContracts = await _context.Accounts.Where(a => (a.Lenderid == userID || a.Borrowerid == userID) && (a.Status == "Accepted" || a.Status == "AwaitingReturnApproval")).ToListAsync();
            return listOfOngoingContracts;
            //If the list is empty, it means the user has no ongoing contracts. If the list is not empty, it means the user has ongoing contracts.
        }

        public async Task<List<Account>> CompletedContracts(string userID)
        {
            if (userID == null)
            {
                return null;
            }
            var listOfCompletedContracts = await _context.Accounts.Where(a => (a.Lenderid == userID || a.Borrowerid == userID) && a.Status == "Completed").ToListAsync();
            return listOfCompletedContracts;
            //If the list is empty, it means the user has no completed contracts. If the list is not empty, it means the user has completed contracts.
        }



        /////////////////////////////////////////// GENERAL METHODS OVER////////////////////////////////////////////////////////////////////////////


        /////////////////////////////////////////// LENDER METHODS ////////////////////////////////////////////////////////////////////////////

        public async Task<List<Account>> GetPendingContractsForTheLender(string lenderId)
        {
            Console.WriteLine("Inside the Repository ~ \n");
            Console.WriteLine($"The lender ID we have recieved is - {lenderId}");

            var pendingContractsForTheLender = await _context.Accounts.Where(a => a.Lenderid == lenderId && a.Status == "Pending").ToListAsync();
            Console.WriteLine($"\nThis is what we have recieved from the database - {pendingContractsForTheLender}");
            return pendingContractsForTheLender;
        }



        public void checkDatabaseDetails() {
            var response =  _context.Database.GetDbConnection();

            Console.WriteLine($"Server: {response.DataSource}");
            Console.WriteLine($"Database: {response.Database} ");
        
        }


        //This is for the lender to create a Pending contract

        public async Task<bool> SetAccountData(Account account)
        {
            

            Console.WriteLine("\nInside the SetAccount method in repository - \n");
            Console.WriteLine($"\nThis is the account object pushed into the table - {account} \n");

            await _context.Accounts.AddAsync(account);
            try
            {
                await _context.SaveChangesAsync();

            }
            catch (Exception e)
            {
                Console.WriteLine("There has been an error");
                Console.WriteLine(e.Message);
                Console.WriteLine(e.ToString());

                Console.WriteLine("\nINNER EXCEPTION DETAILS\n");
                Console.WriteLine(e.InnerException?.ToString());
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

        //This is for the lender to accept a return request
        public async Task<bool> AcceptReturnRequestByLender(string transactionId)
        {
            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Status == "AwaitingReturnApproval");
            if (account == null)
            {
                Console.WriteLine("No such entry exists here");
                return false;

            }

            try
            {
                account.Status = "Completed";
                await _context.SaveChangesAsync();
                return true;
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }
            


        }

        //This is for the lender to reject a return request.
        public async Task<bool> RejectReturnRequestByLender(string transactionId)
        {
            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Status == "AwaitingReturnApproval");
            if (account == null)
            {
                Console.WriteLine("No such entry exists here");
                return false;

            }

            try
            {
                account.Status = "Accepted"; //reverting to the old status
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }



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

        //This is for the borrower to return the item he has borrowed from the lender
        public async Task<bool>returnItem(string transactionId)
        {
            try
            {
                Account accountFetched = await _context.Accounts.FirstOrDefaultAsync(a => a.Transactionid == transactionId && a.Status == "Accepted");
                
                accountFetched.Status = "AwaitingReturnApproval";
                await _context.SaveChangesAsync();
                return true;
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }

            //Once this is done, the return button will be disabled. The object with details layout will still be visible in the Accepted TAB. However, you won't see the ReturnButton enabled.
        }




    }
}
