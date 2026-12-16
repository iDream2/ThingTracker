using Microsoft.Extensions.Options;
using DataAccessLayer;
using DataAccessLayer.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ThingTrackerAPILayer.DTOs;
using ThingTrackerAPILayer.Services;
using Microsoft.Data.SqlClient;

namespace ThingTrackerAPILayer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            

            //HttpClient for the ThingTrackerService to the communicate with the Authentication Sercvice
            builder.Services.AddHttpClient();
            
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            //Register Cloudinary Services -
            builder.Services.Configure<CloudinarySettings>(builder.Configuration.GetSection("CloudinarySettings"));
            builder.Services.AddScoped<CloudinaryService>();




            // TO BE DELETED LATER, JUST CHECKING THE CONFIGURATION AND THE LOCAL CONNECTION ISSUE.

            var root = (IConfigurationRoot)builder.Configuration;

            foreach (var provider in root.Providers)
            {
                if(provider.TryGet("ConnectionStrings:THINGTRACKERSERVICEDB", out var value))
                {
                    var server = new SqlConnection(value).DataSource;
                    Console.WriteLine($"{provider}:{server}");
                    
                }
                
            }



            //Adding CORS policy to allow requests from the frontend application
            var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();



            //CORS policy configuration
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("FrontendPolicy", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                });
            });


            //JWT configuration for validating the users
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
                        )
                };
            });

            //register DBContext-
            builder.Services.AddDbContext<ThingtrackerservicedbContext>(options => options.UseSqlServer(
                builder.Configuration.GetConnectionString("THINGTRACKERSERVICEDB"),
                sqlOptions => {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null


                        );
                }


                ));

            //register Reposittory
            builder.Services.AddScoped<Repository>();


            var app = builder.Build();

          

            
            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseCors("FrontendPolicy");
            app.MapControllers();

            app.Run();
        }
    }
}
