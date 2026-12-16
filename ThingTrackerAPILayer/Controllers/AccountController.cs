using DataAccessLayer;
using DataAccessLayer.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using ThingTrackerAPILayer.DTOs;
using System.Net.Http.Headers;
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
        HttpClient _httpClient;

        public AccountController(Repository repository, CloudinaryService cloudinaryService, HttpClient httpClient)
        {
            _repository = repository;
            _cloudinaryService = cloudinaryService;
            _httpClient = httpClient;
        }


 

        [NonAction]
        public string GenereateTransactionID()
        {
            Console.WriteLine("\n===================================Inside the Generate TransactionID==================================\n");
            //logic for generating a transactionID
            string result = "";

            char[] alphaNumeric = "1234567890abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

            //Console.WriteLine("Testing the method by invokling a random character, the 23rd character in the array " + alphaNumeric[22]);
            int diceRoll1 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll2 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll3 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll4 = RandomNumberGenerator.GetInt32(0, 62);
            

            result = $"T{alphaNumeric[diceRoll1]}{alphaNumeric[diceRoll2]}{alphaNumeric[diceRoll3]}{alphaNumeric[diceRoll4]}";

            return result;
        }



        //public Task<IActionResult> GetUserObjectFromAuthenticationService()
        //{
        //    //just querying the authentication service for no reason. JUST TO UNDERSTAND CLIENT TO CLIENT COMMUNICATION
        //    return Ok("Nonsense");
        //}


        /////////////////////////////////////////////////////////////////////////GENERAL ENDPOINT///////////////////////////////////////////////////////////////

        [Authorize]
        [HttpGet("OngoingContracts")]
        public async Task<IActionResult> OngoingContracts()
        {
            Console.WriteLine("Currently ongoing contracts available here.");
            string userID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if(userID == null)
            {
                return BadRequest("User ID not found in the token.");
            }

            var recievedListOfOngoingContracts = await _repository.CurrentOngoingContracts(userID);
            if(recievedListOfOngoingContracts  == null)
            {
                return BadRequest("Accepted Contract doesn't exist");
            }
            return Ok(recievedListOfOngoingContracts);

        }


        [Authorize]
        [HttpGet("CompletedContracts")]
        public async Task<IActionResult> ViewCompletedContracts()
        {
            Console.WriteLine("Currently completed contracts available here.");
            string userID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userID == null)
            {
                return BadRequest("User ID not found in the token.");
            }
            var recievedListOfCompletedContracts = await _repository.CompletedContracts(userID);
            if (recievedListOfCompletedContracts == null)
            {
                return BadRequest("Completed Contract doesn't exist");
            }
            return Ok(recievedListOfCompletedContracts);
        }



        /////////////////////////////////////////////////////////////////////////GENERAL ENDPOINT///////////////////////////////////////////////////////////////

        ///////////////////////////////////////////////////////////////////LENDER HTTP METHODS///////////////////////////////////////////////////////////////

        [Authorize]
        [HttpPost("createContract")]
        public async Task<IActionResult> CreateContract([FromForm] RecieveDataDTO dataRecieved)
        {
            _repository.checkDatabaseDetails();


            Console.WriteLine("\nInside Create Contract Method\n");
            //Things to add -
            //1) Create an unique transactionID and set it to a variable
            string transactionID = GenereateTransactionID();
            Console.WriteLine($"This is the transactionID generated - {transactionID}");
            //2) Using the claims of the token, query the Authentication Service, to gather the userId of the lender and the first name associated with the userID
            var lenderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            Console.WriteLine($"This is the lenderID generated - {lenderId}");
            if (lenderId == null)
            {
                return Unauthorized("No such user exists in our database.");
            }

            var token = Request.Headers.Authorization.ToString();

            var borrowerId = dataRecieved.Borrowerid;

            //You also have to check if the borrower exists in the database - 
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://thingtrackerauthservice-huhefzfhbagdeuh6.southindia-01.azurewebsites.net/internalAPI/details/check/{borrowerId}");

            
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(token);

            Console.WriteLine($"This is the request object-{request}");

            var checkBorrowerStatusResponse = await _httpClient.SendAsync(request);

            bool checkBorrowerStatus = await checkBorrowerStatusResponse.Content.ReadFromJsonAsync<bool>();

            Console.WriteLine($"Does the borrower exist? - {checkBorrowerStatus}");

             if (!checkBorrowerStatus)
            {
                return NotFound("Borrower with the ID not found.");
            }

            using var requestForBorrowerFirstName = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://thingtrackerauthservice-huhefzfhbagdeuh6.southindia-01.azurewebsites.net/internalAPI/details/{borrowerId}"
                );

            requestForBorrowerFirstName.Headers.Authorization = AuthenticationHeaderValue.Parse(token);

            Console.WriteLine($"Request Object for Borrower's First Name - {requestForBorrowerFirstName}");

            using var requestForLenderFirstName = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://thingtrackerauthservice-huhefzfhbagdeuh6.southindia-01.azurewebsites.net/internalAPI/details/{lenderId}"
                );

            requestForLenderFirstName.Headers.Authorization = AuthenticationHeaderValue.Parse(token);

            Console.WriteLine($"Request Object for Lender's First Name - {requestForLenderFirstName}");

            var lenderFirstNameResponse = await _httpClient.SendAsync(requestForLenderFirstName);
            var borrowerFirstNameResponse = await _httpClient.SendAsync(requestForBorrowerFirstName);

                  
    
            string lenderFirstName = await lenderFirstNameResponse.Content.ReadAsStringAsync();
            string borrowerFirstName = await borrowerFirstNameResponse.Content.ReadAsStringAsync();

            Console.WriteLine($"This is the firstName for the lender - {lenderFirstName}");
            Console.WriteLine($"This is the firstName for the borrower - {borrowerFirstName}");


            //3) Inital status of the contract
            string status = "Pending";


            //4) Converting the image to a cloudinary link and getting it's version and the publicId
            if(dataRecieved.Avatar == null) {

                return BadRequest("Didn't recieve the image from the form");
            }
            
            var uploadResult = await _cloudinaryService.UploadImage(dataRecieved.Avatar);

            if (uploadResult == null)
            {
                return StatusCode(502, "Image upload returned with no result");
                    
            }

            Console.WriteLine($"Cloudinary Status - {uploadResult.StatusCode}");
            Console.WriteLine($"Public Cloudinary ID for the image - {uploadResult.PublicId}");
            Console.WriteLine($"Cloudinary Status - {uploadResult.Version}");
            Console.WriteLine($"Cloudinary Error message - {uploadResult?.Error?.Message}");



            //Convert the RecieveDTO object to an Account Object
            Account newRecord = new Account
            {
                Transactionid = transactionID,
                Lenderid = lenderId,
                Borrowerid = borrowerId,
                AvatarPublicId = uploadResult.PublicId, //added the publicId of the object that we stored in the cloudinary
                AvatarVersion = uploadResult.Version.ToString(), //added the version name of the image stored in the cloudinary
                Objectname = dataRecieved.Objectname,
                Lendername = lenderFirstName,
                Borrowername = borrowerFirstName,
                Dateoflending = dataRecieved.Dateoflending,
                Returndate = dataRecieved.Returndate,
                Status = status,
                Timeofagreement = DateTime.UtcNow //CurrentDateandTime - Take sysdateandtime


            };

            Console.WriteLine("\nTo check if the cloudinary service is working properly or not - \n");
            Console.WriteLine($"publicId - {newRecord.AvatarPublicId}");

            bool result  = await _repository.SetAccountData(newRecord);
            if (!result)
            {
                return BadRequest("Couldn't create the contract");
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

            Console.WriteLine("Inside the OutgoingPendingContracts Method in the API layer~ \n");
            Console.WriteLine($"The lenderID we have from the request is - {lenderId}");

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
        [HttpDelete]
        public async Task<IActionResult> DeleteContractByLender(string transactionId)
        {
            string lenderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            bool status = await _repository.DeleteContractByLender(transactionId, lenderId);
            if (!status)
            {
                return BadRequest("Contract couldn't be deleted");
            }
            return Ok("Contract Deleted");
        }

        [Authorize]
        [HttpPost("{transactionId}/acceptReturnRequest")]
        public async Task<IActionResult> AcceptReturnRequest(string transactionId)
        {

            string lenderID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            Console.WriteLine($"The lender is {lenderID}");
            bool status = await _repository.AcceptReturnRequestByLender(transactionId);
            if (status)
            {
                return Ok("Return request has been accepted by you. Transaction will be marked as Completed");
            }

            return BadRequest("Return request couldn't be accepted.Contract status stays as Accepted");
        }

        [Authorize]
        [HttpPost("{transactionId}/rejectReturnRequest")]
        public async Task<IActionResult> RejectReturnRequest(string transactionId)
        {
            var status = await _repository.RejectReturnRequestByLender(transactionId);
            if (!status)
            {
                return BadRequest("Return couldn't be rejected");
            }

            return Ok("Return has been rejected");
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

            return Ok("Contracted has been accepted");
        }


        //You are the borrower and it will display all the contracts that are to be accepted by you
        [Authorize]
        [HttpGet("incomingPendingContracts")] 
        public async Task<IActionResult> IncomingPendingContracts()
        {

            _repository.checkDatabaseDetails();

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
                return BadRequest("Couldn't reject the incoming request");
            }

            return Ok("Request has been rejected");
        }


        [Authorize]
        [HttpGet("{transactionId}/ReturnItem")]
        public async Task<IActionResult> ReturnItem(string transactionId)
        {
            //you'll view the contracts you have accepted as borrower. There will be a Return button and you'll just click it to initiate the return process.
            //Once the Return process is inititaed, it will display on top of the object layout that the item is pending return approval.
            //You'll change the status of the database entry for this particular item to - AwaitingReturnApproval
            bool status = await _repository.returnItem(transactionId);

            if (status)
            {
                return Ok("Return process is initiated for the item");
            }

            return BadRequest("The item doesn't exist");

        }




        ////////////////////////////////////////////////////////////////BORROWER HTTP METHODS END///////////////////////////////////////////////////////////////




    }
}
