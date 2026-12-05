using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public struct SafeArea
    {
        public float Top;
        public float Right;
        public float Bottom;
        public float Left;

        internal static SafeArea From(JToken token)
        {
            var area = new SafeArea();
            if (token is JObject obj)
            {
                area.Top = ReadFloat(obj, "top");
                area.Right = ReadFloat(obj, "right");
                area.Bottom = ReadFloat(obj, "bottom");
                area.Left = ReadFloat(obj, "left");
            }

            return area;
        }

        private static float ReadFloat(JObject obj, string name)
        {
            if (obj[name] is JValue value && (value.Type == JTokenType.Float || value.Type == JTokenType.Integer))
            {
                return (float)value;
            }

            return 0f;
        }

        public override string ToString()
        {
            return $"top={Top} right={Right} bottom={Bottom} left={Left}";
        }
    }
}
