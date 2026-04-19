using UnityEngine;
using SQLite4Unity3d;

public class TransactionData
{
    [PrimaryKey, AutoIncrement]
    public int TransactionId { get; set; }

    public int PurchaserId { get; set; }
    public int ItemId { get; set; }
    public bool Status { get; set; }

}
