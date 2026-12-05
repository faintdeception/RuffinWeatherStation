namespace RuffinWeatherStation.Pages;

public partial class WeatherHome
{
    private void SwitchToLongTermAnalysis()
    {
        showShortTermAnalysis = false;
        StateHasChanged();
    }

    private void SwitchToShortTermAnalysis()
    {
        showShortTermAnalysis = true;
        StateHasChanged();
    }

    private async Task AnalyzePeriod(int days)
    {
        var requestId = ++analysisRequestId;
        analysisPeriod = days;
        try
        {
            var result = await TemperatureService.GetAnalysisAsync(days);
            if (requestId == analysisRequestId)
            {
                analysisResult = result;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error analyzing weather over {days} days: {ex.Message}");
        }

        StateHasChanged();
    }

    private async Task AnalyzeRecentPeriod(int hours)
    {
        var requestId = ++recentAnalysisRequestId;
        analysisHours = hours;
        try
        {
            var result = await TemperatureService.GetRecentAnalysisAsync(hours);
            if (requestId == recentAnalysisRequestId)
            {
                recentAnalysisResult = result;
            }

            var lightLevels = await TemperatureService.GetRecentLightLevelsAsync(hours);
            if (requestId == recentAnalysisRequestId)
            {
                recentLightLevels = lightLevels;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error analyzing recent weather over {hours} hours: {ex.Message}");
        }

        StateHasChanged();
    }
}
