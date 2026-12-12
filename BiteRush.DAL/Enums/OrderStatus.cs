using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiteRush.DAL.Enums
{
    public enum OrderStatus
    {
        Pending,
        Preparing,
        OutForDelivery,
        Cancelled,
        Delivered
    }
}
