using Microsoft.Data.Sqlite;
using(var conn = new SqliteConnection(\"Data Source=src/API/hosteleria_final.db\")) {
    conn.Open();
    var cmd = conn.CreateCommand();
    cmd.CommandText = \"PRAGMA table_info(ProductoCategoria);\";
    using(var reader = cmd.ExecuteReader()) {
        while(reader.Read()) Console.WriteLine($\"{reader.GetString(1)}\");
    }
}
