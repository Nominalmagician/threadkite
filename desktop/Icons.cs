using System.Collections.Generic;
using System.Windows.Media;
namespace ThreadKite
{
    internal static class Icons
    {
        static readonly Dictionary<string,Geometry> cache=new Dictionary<string,Geometry>();
        public static Geometry Get(string key) {
            Geometry g;if(cache.TryGetValue(key,out g))return g;
            string d;
            switch(key) {
                case "grid":d="M3 4 Q3 3 4 3 H9 Q10 3 10 4 V9 Q10 10 9 10 H4 Q3 10 3 9Z M14 4 Q14 3 15 3 H20 Q21 3 21 4 V9 Q21 10 20 10 H15 Q14 10 14 9Z M3 15Q3 14 4 14H9Q10 14 10 15V20Q10 21 9 21H4Q3 21 3 20Z M14 15Q14 14 15 14H20Q21 14 21 15V20Q21 21 20 21H15Q14 21 14 20Z";break;
                case "board":d="M4 4H20Q22 4 22 6V18Q22 20 20 20H4Q2 20 2 18V6Q2 4 4 4Z M8.7 4V20 M15.3 4V20";break;
                case "list":d="M3 5H5 M9 5H21 M3 12H5 M9 12H21 M3 19H5 M9 19H21";break;
                case "history":d="M3 4V10H9 M3 10A9.2 9.2 0 1 1 5 18 M12 7V12L15 14";break;
                case "clock":d="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M12 7V12L15 14";break;
                case "star":d="M12 2L15.1 8.5L22 9.4L17 14.3L18.2 21.3L12 18L5.8 21.3L7 14.3L2 9.4L8.9 8.5Z";break;
                case "archive":d="M3 4H21V8H3Z M5 8V19Q5 21 7 21H17Q19 21 19 19V8 M10 12H14";break;
                case "undo":d="M4 10H14A6 6 0 0 1 14 22H10 M10 4L4 10L10 16";break;
                case "stack":d="M2 7L12 2L22 7L12 12Z M2 12L12 17L22 12 M2 17L12 22L22 17";break;
                case "cube":d="M3 7L12 2L21 7V17L12 22L3 17Z M3 7L12 12L21 7 M12 12V22 M7 5L16 10";break;
                case "code":d="M7 6L2 12L7 18 M17 6L22 12L17 18 M14 3L10 21";break;
                case "folder":d="M2 6Q2 4 4 4H9L12 7H20Q22 7 22 9V18Q22 20 20 20H4Q2 20 2 18Z";break;
                case "layers":d="M4 4H20V20H4Z M4 9H20 M10 9V20";break;
                case "music":d="M8 17V5L21 3V15 M8 9L21 7 M8 17A3 2.6 0 1 1 2 17A3 2.6 0 1 1 8 17 M21 15A3 2.6 0 1 1 15 15A3 2.6 0 1 1 21 15";break;
                case "chart":d="M3 3V21H22 M8 16V11 M13 16V6 M18 16V9";break;
                case "mobile":d="M7 2H17Q19 2 19 4V20Q19 22 17 22H7Q5 22 5 20V4Q5 2 7 2Z M11 18H13";break;
                case "settings":d="M10 2H14L15 5L17 6L20 5L22 9L20 11V13L22 15L20 19L17 18L15 19L14 22H10L9 19L7 18L4 19L2 15L4 13V11L2 9L4 5L7 6L9 5Z M15.5 12A3.5 3.5 0 1 1 8.5 12A3.5 3.5 0 1 1 15.5 12";break;
                case "run":d="M20 8A9 9 0 1 1 10 3 M14.1 3.2L14.3 3.3M17.6 4.7L17.8 4.8";break;
                case "chat":d="M5 3H19Q22 3 22 6V15Q22 18 19 18H9L4 22V18Q2 18 2 15V6Q2 3 5 3Z M7 8H17 M7 13H13";break;
                case "alert":d="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M12 7V13M12 16V16.5";break;
                case "check":d="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M8 12L11 15L16 9";break;
                case "tick":d="M4 12L9 17L20 6";break;
                case "pause":d="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M10 9V15M14 9V15";break;
                case "search":d="M18 10.5A7.5 7.5 0 1 1 3 10.5A7.5 7.5 0 1 1 18 10.5 M16 16L22 22";break;
                case "eye":d="M2 12Q12 -3 22 12Q12 27 2 12Z M15 12A3 3 0 1 1 9 12A3 3 0 1 1 15 12";break;
                case "hidden":d="M3 3L21 21M6 7Q3 9 2 12Q8 21 16 18 M9 5Q17 3 22 12L19 16 M10 10Q8 15 14 15";break;
                case "refresh":d="M3 11A9 9 0 0 1 20 8 M20 3V8H15 M21 13A9 9 0 0 1 4 16 M4 21V16H9";break;
                case "monitor":d="M4 4H20Q22 4 22 6V15Q22 17 20 17H4Q2 17 2 15V6Q2 4 4 4Z M12 17V21M8 21H16";break;
                case "sun":d="M17 12A5 5 0 1 1 7 12A5 5 0 1 1 17 12 M12 2V4 M12 20V22 M2 12H4 M20 12H22 M5 5L6.4 6.4 M17.6 17.6L19 19 M5 19L6.4 17.6 M17.6 6.4L19 5";break;
                case "moon":d="M21 14A9 9 0 0 1 10 3A9.2 9.2 0 1 0 21 14Z";break;
                case "sort":d="M3 5H21M6 12H18M9 19H15";break;
                case "right":d="M9 5L16 12L9 19";break;
                case "down":d="M5 9L12 16L19 9";break;
                case "arrow":d="M5 12H19M13 6L19 12L13 18";break;
                case "external":d="M14 3H21V10M21 3L11 13M18 13V19Q18 21 16 21H5Q3 21 3 19V8Q3 6 5 6H11";break;
                case "mini":d="M3 4H21V20H3Z M11 11H18V17H11Z";break;
                case "expand":d="M3 9V3H9 M15 3H21V9 M21 15V21H15M9 21H3V15";break;
                case "pin":d="M14 3L21 10M15 4L10 9L6 10L4 12L12 20L14 18L15 14L20 9M8 16L3 21";break;
                case "children":d="M15 21V19Q15 15 11 15H6Q2 15 2 19V21 M12 7.8A3.6 3.6 0 1 1 4.8 7.8A3.6 3.6 0 1 1 12 7.8 M16 5Q21 8 16 11 M18 15Q22 16 22 21";break;
                case "note":d="M5 3H19Q21 3 21 5V15L15 21H5Q3 21 3 19V5Q3 3 5 3Z M14 21V15H21 M8 8H16 M8 12H12";break;
                case "info":d="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M12 16V11H11M12 7V7.5";break;
                case "power":d="M12 2V12M7 5A9 9 0 1 0 17 5";break;
                case "close":d="M5 5L19 19M5 19L19 5";break;
                case "max":d="M5 5H19V19H5Z";break;
                case "plus":d="M4 12H20M12 4V20";break;
                case "min":d="M5 12H19";break;
                case "restore":d="M4 8H16V20H4Z M8 8V4H20V16H16";break;
                case "edit":d="M3 16L16 3L21 8L8 21H3Z M13 6L18 11";break;
                case "palette":d="M12 2C6 2 2 6.3 2 12C2 17.4 6.2 22 11.8 22C14.6 22 15.4 20.1 14.2 18.3C13 16.4 14.3 14.8 16.1 14.8H18C21 14.8 22 13.1 22 10.8C22 5.7 17.2 2 12 2Z M6.5 12.8L6.5 13.1 M8.4 8.1L8.4 8.4 M12.7 6.6L12.7 6.9 M17 8.4L17 8.7";break;
                case "fit":d="M3 8V4H7 M17 4H21V8 M21 16V20H17 M7 20H3V16 M7 8H17V16H7Z";break;
                default:d="M4 12H20";break;
            }
            g=Geometry.Parse(d);g.Freeze();cache[key]=g;return g;
        }
    }
}
