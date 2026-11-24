using DataAccessLayer;
using DataAccessLayer.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using ThingTrackerAPILayer.DTOs;

using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;
using ThingTrackerAPILayer.Services;
namespace ThingTrackerAPILayer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        Repository _repository;
        CloudinaryService _cloudinaryService;

        public AccountController(Repository repository, CloudinaryService cloudinaryService)
        {
            _repository = repository;
            _cloudinaryService = cloudinaryService;
        }


 

        [NonAction]
        public string GenereateTransactionID()
        {
            //logic for generating a transactionID
            string result = "";

            char[] alphaNumeric = "1234567890".ToCharArray();

            Console.WriteLine("Testing the method by invokling a random character, the 23rd character in the array " + alphaNumeric[22]);
            int diceRoll1 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll2 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll3 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll4 = RandomNumberGenerator.GetInt32(0, 62);
            

            result = $"T{alphaNumeric[diceRoll1]}{alphaNumeric[diceRoll2]}{alphaNumeric[diceRoll3]}{alphaNumeric[diceRoll4]}";

            return result;
        }


        [Authorize]
        //public Task<IActionResult> GetUserObjectFromAuthenticationService()
        //{
        //    //just querying the authentication service for no reason. JUST TO UNDERSTAND CLIENT TO CLIENT COMMUNICATION
        //    return Ok("Nonsense");
        //}


        /////////////////////////////////////////////////////////////////////////TEMPORARY ENDPOINT///////////////////////////////////////////////////////////////
  




        /////////////////////////////////////////////////////////////////////////TEMPORARY ENDPOINT///////////////////////////////////////////////////////////////

        ///////////////////////////////////////////////////////////////////LENDER HTTP METHODS///////////////////////////////////////////////////////////////

        [Authorize]
        [HttpPost("createContract")]
        public async Task<IActionResult> CreateContract([FromForm] RecieveDataDTO dataRecieved)
        {
            //Things to add -
            //1) Create an unique transactionID and set it to a variable
            string transactionID = GenereateTransactionID();

            //2) Using the claims of the token, query the Authentication Service, to gather the userId of the lender and the first name associated with the userID
            var lenderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;



            if (lenderId == null)
            {
                return Unauthorized();
            }
            //3) Inital status of the contract
            string status = "Pending";


            //4) Converting the image to a cloudinary link and getting it's version and the publicId
            var uploadResult = await _cloudinaryService.UploadImage(dataRecieved.Avatar);


            //Convert the RecieveDTO object to an Account Object
            Account newRecord = new Account
            {
                Borrowerid = dataRecieved.Borrowerid,
                AvatarPublicId = uploadResult.PublicId, //added the publicId of the object that we stored in the cloudinary
                AvatarVersion = uploadResult.Version.ToString(), //added the version name of the image stored in the cloudinary
                Objectname = dataRecieved.Objectname, 
                Dateoflending = dataRecieved.Dateoflending,
                Returndate = dataRecieved.Returndate,
                Transactionid = transactionID,
                Status = status


            };

            bool result  = await _repository.SetAccountData(newRecord);
            if (!result)
            {
                return BadRequest();
            }
            return Ok("Contract Created");

        }

        //You are the lender and you want the borrower to accept the contract. You'll see all the methods for the borrower to accept.
        [Authorize]
        [HttpGet("OutgoingPendingContracts")]
        public async Task<IActionResult> OutgoingPendingContracts() 
        {
            //You are the lender and you can see what contracts created by you are still to be accepted
            string lenderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;



            //for the lender

            if (lenderId == null)
            {
                return BadRequest("No pending contracts created by you");
            }

            //query to the ThingTrackerServiceDB to fetch the details 
            List<Account> pendingContractsForTheLender = await _repository.GetPendingContractsForTheLender(lenderId);
            //We'll later use a DTO here, so that no all the details are exposed here
            return Ok(pendingContractsForTheLender);


        }


        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DeleteContractByLender(string transactionId)
        {
            string lenderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            bool status = await _repository.DeleteContractByLender(transactionId, lenderId);
            if (!status)
            {
                return BadRequest();
            }
            return Ok("Contract Deleted");
        }




        ////////////////////////////////////////////////////////////////LENDER HTTP METHODS END///////////////////////////////////////////////////////////////



        ////////////////////////////////////////////////////////////////BORROWER HTTP METHODS///////////////////////////////////////////////////////////////


        [Authorize]
        [HttpPost("{transactionId}/accept")]
        public async Task<IActionResult> AcceptContract(string transactionId)
        {
            //Again, we'll get the userID from the JWT token
            var borrowerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;



            if (borrowerId == null)
            {
                return Unauthorized();
            }

            bool result = await _repository.AcceptContractRepMethod(transactionId, borrowerId);

            if (!result) // if result is false . !result will be true. And this would be executed. That means that repository could not find the account with these details 
            {
                return BadRequest($"The contract couldnot be accepted,{borrowerId} for transaction ID - {transactionId}");
            }

            return Ok();
        }


        //You are the borrower and it will display all the contracts that are to be accepted by you
        [Authorize]
        [HttpGet("incomingPendingContracts")] 
        public async Task<IActionResult> IncomingPendingContracts()
        {
            //You are the borrower and you have to either delete or accept the contract. //
            string borrowerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
           
    


            //for the borrower
            
            if (borrowerId == null)
            {
                return BadRequest("No incoming contracts for you");
            }

            //query to the ThingTrackerServiceDB to fetch the details 
            List<Account>pendingContractsForTheBorrower =  await _repository.GetPendingContractsForTheBorrower(borrowerId);
            //We'll later use a DTO here, so that no all the details are exposed here
            return Ok(pendingContractsForTheBorrower);
        }



        //To reject the contract created

        [Authorize]
        [HttpPost("{transactionId}/reject")]
        public async Task<IActionResult> RejectContract(string transactionId)
        {
            //Again, we'll get the userID from the JWT token
            var borrowerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (borrowerId == null)
            {
                return Unauthorized();
            }

            bool result = await _repository.RejectContractByBorrower(transactionId, borrowerId);

            if (!result)
            {
                return BadRequest();
            }

            return Ok();
        }




        ////////////////////////////////////////////////////////////////BORROWER HTTP METHODS END///////////////////////////////////////////////////////////////




    }
}
