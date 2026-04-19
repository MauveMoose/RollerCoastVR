using UnityEngine;
using SQLite4Unity3d;

public class PlayerData
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Username { get; set; }
    public string Password { get; set; }
}
