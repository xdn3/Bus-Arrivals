using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Bus.Pages;

public class stopTimes //API getStopArrivals response object.
{
    public required string route_code { get; set; }
    public required string veh_code { get; set; }
    public required string btime2 { get; set; }
    public string? line_code { get; set; }
    public string? line_id { get; set; }
    public string? stop { get; set; }
    public string? line_name { get; set; }
    public string? distance { get; set; }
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
    public string? stop { get; set; }
}
public class vehiclePosition //API getBusLocation response object.
{
    public string VEH_NO { get; set; }
    public string CS_DATE { get; set; }
    public string CS_LAT { get; set; }
    public string CS_LNG { get; set; }
    public string ROUTE_CODE { get; set; }
}
public class stopPosition //API getStopNameAndXY response object.
{
    public string stop_descr { get; set; }
    public string stop_descr_matrix_eng { get; set; }
    public string stop_lat { get; set; }
    public string stop_lng { get; set; }
    public string stop_heading { get; set; }
    public string stop_id { get; set; }
}
public class Leg
{
    public List<object> steps { get; set; }
    public double weight { get; set; }
    public string summary { get; set; }
    public double duration { get; set; }
    public double distance { get; set; }
}

public class distanceAPI
{
    public string code { get; set; }
    public List<Route> routes { get; set; }
    public List<Waypoint> waypoints { get; set; }
}

public class Route
{
    public List<Leg> legs { get; set; }
    public string weight_name { get; set; }
    public double weight { get; set; }
    public double duration { get; set; }
    public double distance { get; set; }
}

public class Waypoint
{
    public string hint { get; set; }
    public List<double> location { get; set; }
    public string name { get; set; }
    public double distance { get; set; }
}
public class IndexModel : PageModel
{
    public static HttpClient client = new();
    private readonly string[] STOP_IDS = ["480019", "480161"]; // Marouda and 2nd Apostolopoulou, respectively. Debugging values: ["061040", "400087", "060299"]
    public static List<stopTimes>? arrivals = new List<stopTimes>();
    private static List<string> allLines = new List<string>();
    public static List<stopRoutes> missingLines = new List<stopRoutes>();
    private static readonly object arrivalsLock = new object();
    private static readonly object fetchLock = new object();
    private static bool fetchStarted;
    public static JsonSerializerOptions options = new JsonSerializerOptions() { RespectNullableAnnotations = true };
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
            allLines.Clear();
            missingLines.Clear();
            List<stopTimes>? newArrivals = new List<stopTimes>();

            foreach (string i in STOP_IDS)
            {
                try
                {
                    string timesResponse = await client.GetStringAsync("http://telematics.oasa.gr/api/?act=getStopArrivals&p1=" + i);
                    string routesResponse = await client.GetStringAsync("https://telematics.oasa.gr/api/?act=webRoutesForStop&p1=" + i);
                    List<stopTimes>? response = JsonSerializer.Deserialize<List<stopTimes>?>(timesResponse);
                    List<stopRoutes>? routes = JsonSerializer.Deserialize<List<stopRoutes>?>(routesResponse);
                    if (response == null)
                    {
                        foreach (stopRoutes route in routes)
                        {
                            if (!missingLines.Any(n => n.RouteDescr == route.RouteDescr))
                            {
                                if (i == "480019") { route.stop = "лаяоуда"; }
                                else if (i == "480161") { route.stop = "2Г апостокопоукоу"; }
                                else if (i == "480050") { route.stop = "абама"; }
                                missingLines.Add(route);
                            }
                        }
                        continue;
                    }
                    foreach (stopTimes resp in response)
                    {
                        foreach (stopRoutes route in routes)
                        {
                            if (resp.route_code == route.RouteCode)
                            {
                                string busPositionsResponse = await client.GetStringAsync("http://telematics.oasa.gr/api/?act=getBusLocation&p1=" + resp.route_code);
                                string stopPositionsResponse = await client.GetStringAsync("http://telematics.oasa.gr/api/?act=getStopNameAndXY&p1=" + i);
                                List<vehiclePosition>? busPositions = JsonSerializer.Deserialize<List<vehiclePosition>?>(busPositionsResponse);
                                List<stopPosition>? stopPositions = JsonSerializer.Deserialize<List<stopPosition>?>(stopPositionsResponse);
                                foreach (vehiclePosition pos in busPositions)
                                {
                                    if (Convert.ToInt64(pos.VEH_NO).ToString() == Convert.ToInt64(resp.veh_code).ToString())
                                    {
                                        string distanceResponse = await client.GetStringAsync($"https://router.project-osrm.org/route/v1/driving/{pos.CS_LNG},{pos.CS_LAT};{stopPositions[0].stop_lng},{stopPositions[0].stop_lat}");
                                        distanceAPI distance = JsonSerializer.Deserialize<distanceAPI>(distanceResponse);
                                        resp.distance = distance.routes[0].distance.ToString();
                                        break;
                                    }
                                }
                                resp.line_id = route.LineID;
                                resp.line_code = route.LineCode;
                                resp.line_name = route.RouteDescr;
                                if (!allLines.Contains(route.LineID))
                                {
                                    allLines.Add(route.LineID);
                                }
                                if (i == "480019") { resp.stop = "лаяоуда"; }
                                else if (i == "480161") { resp.stop = "2Г апостокопоукоу"; }
                                else if (i == "480050") { resp.stop = "абама"; }
                                //if (i == "061040") { resp.stop = "пк. алпекойгпым"; }
                                //else if (i == "400087") { resp.stop = "гсап м.жакгяоу"; }
                                //else if (i == "060299") { resp.stop = "ыдеио"; }
                                newArrivals?.Add(resp);
                                break;
                            }
                        }
                    }
                    foreach (stopRoutes route in routes)
                    {
                        if (!allLines.Contains(route.LineID) && !missingLines.Any(n => n.RouteDescr == route.RouteDescr))
                        {
                            if (i == "480019") { route.stop = "лаяоуда"; }
                            else if (i == "480161") { route.stop = "2Г апостокопоукоу"; }
                            //if (i == "061040") { route.stop = "пк. алпекойгпым"; }
                            //else if (i == "400087") { route.stop = "гсап м.жакгяоу"; }
                            //else if (i == "060299") { route.stop = "ыдеио"; }
                            missingLines.Add(route);
                        }
                    }
                }
                catch (Exception) { }
            }
            lock (arrivalsLock)
            {
                arrivals = newArrivals.OrderBy(i => int.Parse(i.btime2)).ToList<stopTimes>(); ;
            }
            await Task.Delay(10000).ConfigureAwait(false);
        }
    }
}