using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        var client = new HttpClient();
        var content = new StringContent("{\"email\":\"admin@etop.local\",\"password\":\"Admin123!\"}", Encoding.UTF8, "application/json");
        var res = await client.PostAsync("http://localhost:5000/api/auth/login", content);
        var json = await res.Content.ReadAsStringAsync();
        Console.WriteLine(json);
    }
}
