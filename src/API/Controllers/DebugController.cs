using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.Interfaces;

namespace SoftwareHosteleria.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DebugController : ControllerBase
{
    private readonly IEncryptionService _encryptionService;

    public DebugController(IEncryptionService encryptionService)
    {
        _encryptionService = encryptionService;
    }

    [HttpGet("hash/{data}")]
    public async Task<IActionResult> GetHash(string data)
    {
        try 
        {
            var hash = await _encryptionService.GenerateHashAsync(data);
            return Ok(new { data, hash });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("encrypt")]
    public async Task<IActionResult> Encrypt([FromBody] string plainText)
    {
        try 
        {
            var cipherText = await _encryptionService.EncryptAsync(plainText);
            return Ok(new { plainText, cipherText });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("decrypt")]
    public async Task<IActionResult> Decrypt([FromBody] string cipherText)
    {
        try 
        {
            var plainText = await _encryptionService.DecryptAsync(cipherText);
            return Ok(new { cipherText, plainText });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
