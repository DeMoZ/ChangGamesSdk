namespace KruChaang.Games
{
    public enum PurchaseResult
    {
        Success,
        Cancelled,
        Failed,
        NotAvailable,
        SignInNeeded
    }

    internal static class PurchaseResultWire
    {
        public static PurchaseResult Parse(string value)
        {
            switch (value)
            {
                case "success":
                    return PurchaseResult.Success;
                case "cancelled":
                    return PurchaseResult.Cancelled;
                case "failed":
                    return PurchaseResult.Failed;
                case "not-available":
                    return PurchaseResult.NotAvailable;
                case "signin-needed":
                    return PurchaseResult.SignInNeeded;
                default:
                    return PurchaseResult.Failed;
            }
        }

        public static string ToWire(PurchaseResult result)
        {
            switch (result)
            {
                case PurchaseResult.Success:
                    return "success";
                case PurchaseResult.Cancelled:
                    return "cancelled";
                case PurchaseResult.NotAvailable:
                    return "not-available";
                case PurchaseResult.SignInNeeded:
                    return "signin-needed";
                default:
                    return "failed";
            }
        }
    }
}
