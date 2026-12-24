using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using RuffinWeatherStation.Models;
using RuffinWeatherStation.Services;

namespace RuffinWeatherStation.Pages;

public partial class WeatherHome : IDisposable
{
    private static readonly string[] LoadingMessages =
    [
        "I think the server is sleeping...",
        "Waking up the server...",
        "Discombobulating sensors...",
        "Updating the list of suspicious clouds...",
        "Forming clouds...",
        "Checking the server's alarm clock...",
        "Offering the server a cup of coffee...",
        "Negotiating with the snooze button...",
        "Polishing the rain gauge...",
        "Untangling the wind...",
        "Asking the sun to hold that pose...",
        "Herding weather data into formation...",
        "Convincing the thermometer to get out of bed...",
        "Checking under the server's pillow...",
        "Coaxing the humidity out of hiding...",
        "Recalibrating our cloud whisperer...",
        "Warming up the forecast machine...",
        "Counting raindrops very carefully...",
        "Sending a gentle breeze to wake the server...",
        "Checking whether the weather is weathering..."
    ];

    private readonly CancellationTokenSource loadingMessageCancellation = new();
    private int loadingMessageIndex = -1;
    private bool disposed;
    private string LoadingMessage => loadingMessageIndex < 0 ? "Loading..." : LoadingMessages[loadingMessageIndex];

    [Inject] private TemperatureService TemperatureService { get; set; } = default!;
    [Inject] private GardenDataService GardenDataService { get; set; } = default!;
    [Inject] private IJSRuntime JSRuntime { get; set; } = default!;

    private TemperatureMeasurement? measurement;
    private WeatherPrediction? prediction;
    private WeatherAnalysisResult? analysisResult;
    private WeatherAnalysisResult? recentAnalysisResult;
    private List<TemperatureMeasurement>? todaysMeasurements;
    private List<TodayRainfallDataPoint>? rainfallData;
    private WeatherAnalysisResult? recentRainfallAnalysis;
    private string? recentRainfallErrorMessage;
    private bool isRecentRainfallLoading = true;
    private HistoricalDailyRecordResponse? historicalDailyRecord;
    private string? historicalDailyErrorMessage;
    private bool isHistoricalDailyLoading = true;
    private DateTime selectedHistoricalDate = DateTime.Today;
    private const string historicalLocation = "backyard";
    private const int recentRainfallDays = 15;
    private double accumulatedRainfall;
    private TimeSpan elapsedRainfallTime = TimeSpan.Zero;
    private DateTime? firstMeasurementTime;
    private int analysisPeriod = 7; // Default to 7-day analysis
    private int analysisHours = 1; // Default to 1-hour analysis for recent data
    private int analysisRequestId;
    private int recentAnalysisRequestId;
    private int historicalDailyRequestId;
    private bool showShortTermAnalysis = true; // Default to short-term analysis view
    private readonly int deviceOfflineThresholdMinutes = 10; // Consider device offline after 10 minutes of no updates
    private bool isLoading = true;
    private DateTime? nextCacheRefresh;
    private readonly TimeSpan cacheDuration = TimeSpan.FromMinutes(15); // Estimated cache duration
    private string? userTimeZone; // Store user's timezone
    private NwsAlertSummaryData? homeAlertSummary;
    private List<NwsAlertSnapshotData> attentionAlerts = new();
    private bool isAlertSummaryLoading = true;
    private string? alertSummaryLoadError;
    private NwsForecastData? homeForecastSummary;
    private bool isForecastLoading = true;
    private string? forecastLoadError;
    private List<DataPoint> todayLightLevels = new();
    private List<DataPoint> recentLightLevels = new();
    private DateTime? approximateSunriseUtc;
    private DateTime? approximateSunsetUtc;
    private DateTime? daylightSnapshotFetchedAtUtc;
    private string daylightSnapshotLocation = string.Empty;
    private bool usesPriorDaySnapshotForDaylight;

    protected override async Task OnInitializedAsync()
    {
        var loadingMessageTask = UpdateLoadingMessageAsync(loadingMessageCancellation.Token);
        try
        {
            // Get user's timezone first.
            await GetUserTimeZone();

            await Task.WhenAll(
                RefreshWhenLoaded(LoadData()),
                RefreshWhenLoaded(LoadHistoricalDailyRecord()),
                RefreshWhenLoaded(LoadPredictionData()),
                RefreshWhenLoaded(LoadHomeAttentionAlerts()),
                RefreshWhenLoaded(LoadHomeForecastSummary()),
                RefreshWhenLoaded(AnalyzeRecentPeriod(analysisHours)),
                RefreshWhenLoaded(LoadRecentRainfallAnalysis()),
                RefreshWhenLoaded(AnalyzePeriod(analysisPeriod)));
        }
        finally
        {
            StopLoadingMessages();
            await loadingMessageTask;
        }
    }

    private async Task UpdateLoadingMessageAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                if (!isLoading || disposed)
                {
                    return;
                }

                var nextIndex = Random.Shared.Next(LoadingMessages.Length - (loadingMessageIndex >= 0 ? 1 : 0));
                if (loadingMessageIndex >= 0 && nextIndex >= loadingMessageIndex)
                {
                    nextIndex++;
                }

                loadingMessageIndex = nextIndex;
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private void StopLoadingMessages()
    {
        if (!disposed)
        {
            loadingMessageCancellation.Cancel();
        }
    }

    public void Dispose()
    {
        StopLoadingMessages();
        disposed = true;
        loadingMessageCancellation.Dispose();
    }

    private async Task RefreshWhenLoaded(Task loadingTask)
    {
        try
        {
            await loadingTask;
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
        }
    }
}
