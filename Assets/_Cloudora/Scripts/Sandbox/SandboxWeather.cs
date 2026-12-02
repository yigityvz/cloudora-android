using Cloudora.Puzzle;

namespace Cloudora.Sandbox
{
    // Canlı Hava (bölge 30): bölgeye girerken seçilen hava aynı 5 bölüme bilinen bir mekaniği ekler.
    public enum LiveWeather { Sunny, Rainy, Snowy, Windy }

    // Havanın nereden geldiği. Bu fazda yalnızca elle seçim var; gerçek hava durumu servisi ve konum yok (ağ isteği de yok).
    // Sonradan eklenecek kaynak bu arayüzü uygular.
    public interface IWeatherSource
    {
        LiveWeather Current { get; }
    }

    public sealed class ManualWeatherSource : IWeatherSource
    {
        public LiveWeather Current { get; set; }
    }

    public static class LiveWeatherInfo
    {
        public static string Name(LiveWeather w) => w switch
        {
            LiveWeather.Sunny => "Güneşli",
            LiveWeather.Rainy => "Yağmurlu",
            LiveWeather.Snowy => "Karlı",
            _ => "Rüzgârlı"
        };

        public static WeatherType Glyph(LiveWeather w) => w switch
        {
            LiveWeather.Sunny => WeatherType.Sun,
            LiveWeather.Rainy => WeatherType.Rain,
            LiveWeather.Snowy => WeatherType.Snow,
            _ => WeatherType.Wind
        };
    }
}
