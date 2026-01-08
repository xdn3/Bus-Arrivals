using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Linq.Expressions;
using System.Net.Http;
using System.Text.Json;

namespace Bus.Pages;

public enum Stops //Names of stops.
{
    AVANA,
    DUO_APOSTOLOPOULOU,
    MAROUDA,
    PL_AMPELOKHPOI
}
public class stopTimes //API getStopArrivals response object.
{
    public required string route_code { get; set; }
    public required string veh_code { get; set; }
    public required string btime2 { get; set; }
    public string? line_id { get; set; }
    public string? time { get; set; }
    public Stops? stop { get; set; }
    public string? line_name { get; set; }
}
public class stopRoutes //API webRoutesForStop response object.
{
    public required string RouteCode { get; set; }
    public required string LineCode { get; set; }
    public required string hidden { get; set; }
    public required string RouteDescr { get; set; }
    public required string RouteDescrEng { get; set; }
    public required string RouteType { get; set; }
    public required string RouteDistance { get; set; }
    public required string LineID { get; set; }
    public required string LineDescr { get; set; }
    public required string LineDescrEng { get; set; }
    public required string MasterLineCode { get; set; }
}
public class IndexModel : PageModel
{
    private static HttpClient client = new();
    private readonly string[] STOP_IDS = ["061040", "400087 ", "060299 "]; //["480019", "480161", "480050"]; Marouda, 2nd Apostolopoulou and Avana, respectively
    public static List<stopTimes>? arrivals = new List<stopTimes>();
    public static bool done;
    private static Dictionary<Stops, int> countPerStation = new Dictionary<Stops, int>
    {
        {Stops.MAROUDA, 0 }, {Stops.AVANA, 0}, {Stops.DUO_APOSTOLOPOULOU, 0 }
    }; //{Stop name, amount of entries}

    public async Task OnGet()
    {
        _ = Task.Run(fetch); //Start performing API calls in a seperate thread.
    }
    public async void fetch()
    {
        while (true)
        {
            arrivals?.Clear();
            foreach (string i in STOP_IDS)
            {
                try
                {
                    done = false;
                    string timesResponse = await client.GetStringAsync("http://telematics.oasa.gr/api/?act=getStopArrivals&p1=" + i);
                    string routesResponse = await client.GetStringAsync("https://telematics.oasa.gr/api/?act=webRoutesForStop&p1=" + i);
                    JsonSerializerOptions options = new() { RespectNullableAnnotations = true };
                    List<stopTimes>? response = JsonSerializer.Deserialize<List<stopTimes>?>(timesResponse);
                    List<stopRoutes>? routes = JsonSerializer.Deserialize<List<stopRoutes>?>(routesResponse);
                    for (int j = 0; j < response?.Count; j++)
                    {
                        for (int k = 0; j < response.Count; k++)
                        {
                            if (response[j].route_code == routes?[k].RouteCode)
                            {
                                response[j].line_id = routes[k].LineID;
                                response[j].line_name = routes[k].LineDescr;
                                if (i == "480019") { response[j].stop = Stops.MAROUDA;}
                                else if (i == "480161") { response[j].stop = Stops.DUO_APOSTOLOPOULOU;}
                                else if (i == "480050") { response[j].stop = Stops.AVANA;}
                                arrivals?.Add(response[j]);
                                break;
                            }
                        }
                    }
                }
                catch (Exception) { }
            }
            done = true;
            System.Threading.Thread.Sleep(10000);
        }
    }
}
