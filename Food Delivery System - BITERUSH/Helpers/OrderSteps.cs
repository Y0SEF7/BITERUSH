namespace Food_Delivery_System___BITERUSH.Helpers
{
    // The 4 steps of an order shown in the trackers:
    //   0 Order placed  ->  1 Preparing  ->  2 Out for delivery  ->  3 Delivered & paid
    public static class OrderSteps
    {
        // Which step the order is on now (4 = all steps are done)
        public static int Current(string status)
        {
            return status switch
            {
                "Pending" => 0,
                "Preparing" => 1,
                "OutForDelivery" => 2,
                "Delivered" => 4,
                _ => 1                  // Cancelled: only "Order placed" is done
            };
        }

        // "done", "now" or "" (not yet) -> used as a CSS class
        public static string State(string status, int step)
        {
            int current = Current(status);
            if (step < current) return "done";
            if (step == current) return "now";
            return "";
        }
    }
}
