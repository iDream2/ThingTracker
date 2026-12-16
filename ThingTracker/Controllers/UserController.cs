using APILayer.DTOs;
using DataAccessLayer.Models;
using DataAccessLayer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;

namespace APILayer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {

        //Do remember that before pushing the details of the User to the database we need to create their unique userID here and then psuh that to the repository-> Database
        //

        Repository _repository;
        IConfiguration _configuration;
        IPasswordHasher<User> _passwordHasher;
        public UserController(Repository repository, IConfiguration configuraion, IPasswordHasher<User> passwordHasher) 
        {
            _repository = repository;
            _configuration = configuraion;
            _passwordHasher = passwordHasher;
        }


        //unique user ID
        [NonAction]
        public string GenerateUniqueStringID()
        {
            string result = "";

            char[] alphaNumeric = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789".ToCharArray();
            
            Console.WriteLine("Testing the method by invokling a random character, the 23rd character in the array " + alphaNumeric[22] );
            int diceRoll1 = RandomNumberGenerator.GetInt32(0,62);
            int diceRoll2 = RandomNumberGenerator.GetInt32(0,62);
            int diceRoll3 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll4 = RandomNumberGenerator.GetInt32(0, 62);
            int diceRoll5 = RandomNumberGenerator.GetInt32(0, 62);
            
            result = $"{alphaNumeric[diceRoll1]}{alphaNumeric[diceRoll2]}{alphaNumeric[diceRoll3]}{alphaNumeric[diceRoll4]}{alphaNumeric[diceRoll5]}";
            
            return result;
        }

    
        //generate token-
        [NonAction]
        private string GenerateToken(string userId)
        {
            var claims = new[] {
                new Claim(ClaimTypes.NameIdentifier, userId),
                
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));

            var cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(

                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(_configuration.GetValue<double>("DurationInMinutes")),
                signingCredentials: cred
                );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }



    [HttpPost("/register")]
        public async Task< IActionResult >RegisterUser(UserDTO userDto)
        {


        //convert the DTO to an user object. By adding the uniqueID. 
        User userObject = new User
        {
            Firstname = userDto.Firstname,
            Lastname = userDto.Lastname,
            Email = userDto.Email,
            Password = userDto.Password,
            //the uniqueID to be created;
            Userid = GenerateUniqueStringID()

        };

            Console.WriteLine($"The first name of the user object recieved is - {userObject.Firstname}");

            //string hashedPassword = _passwordHasher.HashPassword(userObject, userDto.Password);
            //userObject.Password = hashedPassword;

            //Notice that we haven't created an id field. Because that's an identity column in the database. We'll

            bool status =  await _repository.RegisterUser(userObject);
                
            if (!status)
                {
                    return BadRequest("Could not register user");
                }
        
        
            return Ok("User registerd");
        
    
        }


        [HttpPost("/login")]
        public async Task<IActionResult> LoginUser(LoginDTO loginDTO)
        {
            
            _repository.checkDatabaseDetails();

            User user = new User
            {
                Email = loginDTO.Email,
                Password = loginDTO.Password,
            };

            var userDetails = await _repository.LoginUser(user); 
            if (userDetails  == null)
            {
                return BadRequest("Either the email or the password that you entered is wrong");
            }
            
            
            string tokenUser = GenerateToken(userDetails.Userid);
            return Ok(new {
                token = tokenUser

            });
            
        
        }


        [Authorize]
        [HttpGet("/test")]
        public async Task<IActionResult> Test()
        {
            var userID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userID == null)
            {
                return BadRequest("Details couldn't be extracted for this user.");
            }

            var user = await _repository.GetDetailsUsingUniqueID(userID);

            return Ok(user);
        }


        //Returns the details of the people to the ThingTrackerService, so that they an entry can be created.
        [Authorize]
        [HttpGet("/internalAPI/details/{Userid}")]
        public async Task<string> InteralAPIGetDetails(string Userid)
        {
            var userObject = await _repository.GetDetailsUsingUniqueID(Userid);
            if(userObject == null)
            {
                return "DNE";
            }

            string firstName = userObject.Firstname;
            return firstName;


        }


        [Authorize]
        [HttpGet("/internalAPI/details/check/{borrowerId}")]

        public async Task<bool> InternalAPIBorrowerCheck(string borrowerId)
        {
            bool check = await _repository.CheckBorrower(borrowerId);
            return check;
        }

        //[Authorize]
        //[HttpGet("/getUserUsingUniqueId")]
        //public async Task<IActionResult> Test()
        //{
        //    var userID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //    if (userID == null)
        //    {
        //        return BadRequest("Details couldn't be extracted for this user.");
        //    }
            
        //    var user = await _repository.GetDetailsUsingUniqueID(userID);
            
        //    return Ok(user);
        //}

        
       
        

   


    }

}


