using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Linq.Expressions;
using System.Net.Http;
using System.Text.Json;

namespace Bus.Pages;

public class stopTimes //API getStopArrivals response object.
{
    public required string route_code { get; set; }
    public required string veh_code { get; set; }
    public required string btime2 { get; set; }
    public string? line_id { get; set; }
    public string? stop { get; set; }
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
    private readonly string[] STOP_IDS = ["061040", "400087", "060299"]; //["480019", "480161", "480050"]; Marouda, 2nd Apostolopoulou and Avana, respectively
    public static List<stopTimes>? arrivals = new List<stopTimes>();
    public static bool done;
    private static readonly object arrivalsLock = new object();
    private static readonly object fetchLock = new object();
    private static bool fetchStarted;

    public async Task OnGet()
    {
        StartFetchOnce();
    }
    private void StartFetchOnce()
    {
        if (fetchStarted) return;
        lock (fetchLock)
        {
            if (fetchStarted) return;
            fetchStarted = true;
            _ = Task.Run(() => FetchLoopAsync());
        }
    }
    public async void FetchLoopAsync()
    {
        while (true)
        {
            List<stopTimes>? newArrivals = new List<stopTimes>();
            done = false;

            foreach (string i in STOP_IDS)
            {
                try
                {
                    string timesResponse = await client.GetStringAsync("http://telematics.oasa.gr/api/?act=getStopArrivals&p1=" + i);
                    string routesResponse = await client.GetStringAsync("https://telematics.oasa.gr/api/?act=webRoutesForStop&p1=" + i);
                    JsonSerializerOptions options = new() { RespectNullableAnnotations = true };
                    List<stopTimes>? response = JsonSerializer.Deserialize<List<stopTimes>?>(timesResponse);
                    List<stopRoutes>? routes = JsonSerializer.Deserialize<List<stopRoutes>?>(routesResponse);
                    foreach (stopTimes resp in response)
                    {
                        foreach (stopRoutes route in routes)
                        {
                            if (resp.route_code == route.RouteCode)
                            {
                                resp.line_id = route.LineID;
                                resp.line_name = route.LineDescr;
                                if (i == "061040") { resp.stop = "пк. алпекойгпым"; }
                                else if (i == "400087") { resp.stop = "гсап м.жакгяоу"; }
                                else if (i == "060299") { resp.stop = "ыдеио";}
                                //if (i == "480019") { resp.stop = "лаяоуда"; }
                                //else if (i == "480161") { resp.stop = "2Г апостокопоукоу";}
                                //else if (i == "480050") { resp.stop = "абама";}
                                newArrivals?.Add(resp);
                                break;
                            }
                        }
                    }
                }
                catch (Exception) { }
            }
            lock (arrivalsLock)
            {
                arrivals = newArrivals.OrderBy(i => int.Parse(i.btime2)).ToList<stopTimes>(); ;
                done = true;
            }

            await Task.Delay(10000).ConfigureAwait(false);
        }
    }
}