using Microsoft.Data.Sqlite;
using RegulatoryTicket.Models;
using System.Buffers.Text;
using System.Globalization;

namespace RegulatoryTicket.Service
{
    public class DataService
    {
        private readonly string _dbPath;

        public DataService(IWebHostEnvironment env)
        {
            _dbPath = Path.Combine(env.ContentRootPath, "Data", "RegulatoryTicket.db");
        }

        private string ConnectionString => $"Data Source={_dbPath}";


        public async Task<string> GenerateNewIdAsync(string regulator)
        {
            string prefix = "";

            if (regulator == "PPATK")
                prefix = "P";

            if (regulator == "OJK")
                prefix = "O";

            if (regulator == "KPK")
                prefix = "K";

            if (regulator == "POLRI")
                prefix = "R";


            string yearMonth = DateTime.Now.ToString("yyyyMM");
            string baseId = prefix + yearMonth;

            string lastId = null;

            using (var connection = new SqliteConnection(ConnectionString))
            {
                await connection.OpenAsync();

                string query = @"
                SELECT request_id
                FROM regulatory_report
                WHERE request_id LIKE @BaseId || '%'
                ORDER BY request_id DESC
                LIMIT 1;";

                using (var command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@BaseId", baseId);

                    var result = await command.ExecuteScalarAsync();
                    if (result != null && result != DBNull.Value)
                    {
                        lastId = result.ToString();
                    }
                }
            }

            int newNumber = 1;

            if (!string.IsNullOrEmpty(lastId))
            {
                string lastNumberStr = lastId.Substring(lastId.Length - 4);
                if (int.TryParse(lastNumberStr, out int lastNumber))
                {
                    newNumber = lastNumber + 1;
                }
            }

            string newNumberStr = newNumber.ToString("D4");
            string newId = baseId + newNumberStr;

            return newId;
        }


        public async Task<RegulatoryReportCount> GetReportCount()
        {
            var reportcount = new RegulatoryReportCount();

            try
            {

                using var connection = new SqliteConnection(ConnectionString);
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = @"SELECT
                            SUM(CASE WHEN status = 'NEW' THEN 1 ELSE 0 END) as new_count,
                            SUM(CASE WHEN status = 'On Progress' THEN 1 ELSE 0 END) as on_progress_count,
                            SUM(CASE WHEN status = 'CLOSE' THEN 1 ELSE 0 END) as close_count
                            FROM regulatory_report;";

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    reportcount = new RegulatoryReportCount
                    {
                        new_data = reader.GetString(0),
                        onprogress_data = reader.GetString(1),
                        close_data = reader.GetString(2)
                    };
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }


            return reportcount;
        }

        public async Task<RegulatoryReportList> GetAllReport()
        {
            var reportlist = new RegulatoryReportList();
            reportlist.regulatoryreportlist = new List<RegulatoryReport>();

            try
            {

                using var connection = new SqliteConnection(ConnectionString);
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = "SELECT request_id, permintaan_data, regulator, create_date, status FROM regulatory_report order by create_date desc";

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    // Ambil tanggal string dari DB
                    string tanggalString = reader.GetString(3);

                    // Parsing ke DateTime
                    DateTime tanggalDate = DateTime.Parse(tanggalString);

                    // Format ke "yyyy-MM-dd"
                    string tanggalFormatted = tanggalDate.ToString("yyyy-MM-dd");

                    reportlist.regulatoryreportlist.Add(new RegulatoryReport
                    {
                        request_id = reader.GetString(0),
                        permintaan_data = reader.GetString(1),
                        nama_regulator = reader.GetString(2),
                        tanggal_permintaan = tanggalFormatted,
                        status = reader.GetString(4)
                    });
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }


            return reportlist;
        }

        public async Task<RegulatoryReportList> GetReportbyFilter(RegulatoryReportFilter request)
        {
            var reportlist = new RegulatoryReportList();
            reportlist.regulatoryreportlist = new List<RegulatoryReport>();

            try
            {
                var request_id = string.IsNullOrEmpty(request.requestId) ? "" : request.requestId;
                var permintaan_data = string.IsNullOrEmpty(request.selectedPermintaanData) ? "" : request.selectedPermintaanData;
                var regulator = string.IsNullOrEmpty(request.namaRegulator) ? "" : request.namaRegulator;
                var create_date = string.IsNullOrEmpty(request.tanggalPermintaan) ? "" : request.tanggalPermintaan;
                var status = string.IsNullOrEmpty(request.status) ? "" : request.status;

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    string query = @"
                    SELECT request_id, permintaan_data, regulator, create_date, status
                    FROM regulatory_report
                    WHERE
                        -- Request ID (partial match), jika parameter kosong maka tidak filter
                        (@requstid IS NULL OR @requstid = '' OR request_id LIKE '%' || @requstid || '%')

                        AND

                        -- Nama Regulator (exact match), kosong = tidak filter
                        (@regulator IS NULL OR @regulator = '' OR regulator = @regulator)

                        AND

                        -- Status (exact match), kosong = tidak filter
                        (@status IS NULL OR @status = '' OR status = @status)

                        AND

                        -- Tanggal Permintaan (filter exact date), kosong = tidak filter
                        (@createdate IS NULL OR @createdate = '' OR date(create_date) = date(@createdate))

                        AND

                        -- Permintaan Data (checkbox multiple, di-join pakai semicolon) 
                        -- Jika parameter kosong maka tidak filter
                        -- Filter cari salah satu permintaan data muncul di permintaan_data kolom (yang berupa string dipisah ;)
                        (
                          @permintaandata IS NULL OR @permintaandata = '' 
                          OR EXISTS (
                            SELECT 1
                            FROM (
                                SELECT trim(value) as permintaan
                                FROM (
                                    SELECT
                                        trim(substr(@permintaandata,
                                                    instr(@permintaandata, value),
                                                    length(value))) as value
                                    FROM (
                                        SELECT 'Data Customer' as value UNION ALL
                                        SELECT 'Transaksi Customer' UNION ALL
                                        SELECT 'Data Kasus Money Laundering'
                                    )
                                    WHERE instr(@permintaandata, value) > 0
                                )
                            )
                            WHERE permintaan_data LIKE '%' || permintaan || '%'
                          )
                        )
		
		                    ORDER BY create_date DESC
                    ;";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@requstid", request_id);
                        command.Parameters.AddWithValue("@regulator", regulator);
                        command.Parameters.AddWithValue("@status", status);
                        command.Parameters.AddWithValue("@createdate", create_date);
                        command.Parameters.AddWithValue("@permintaandata", permintaan_data);

                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            // Ambil tanggal string dari DB
                            string tanggalString = reader.GetString(3);

                            // Parsing ke DateTime
                            DateTime tanggalDate = DateTime.Parse(tanggalString);

                            // Format ke "yyyy-MM-dd"
                            string tanggalFormatted = tanggalDate.ToString("yyyy-MM-dd");

                            reportlist.regulatoryreportlist.Add(new RegulatoryReport
                            {
                                request_id = reader.GetString(0),
                                permintaan_data = reader.GetString(1),
                                nama_regulator = reader.GetString(2),
                                tanggal_permintaan = tanggalFormatted,
                                status = reader.GetString(4)
                            });
                        }
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return reportlist;
        }

        public async Task<RegulatoryReportDetail> GetReportByID(string request_id)
        {
            var reportdata = new RegulatoryReportDetail();

            try
            {

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    string query = @"select rr.request_id, rr.judul_request, rr.detail_permintaan,
                                rr.regulator, rr.create_date, rr.document_name, rr.status,
                                rr.user_login, rr.onprogress_date, rr.close_date,
                                c.user_login as comment_login, c.create_date as comment_date 
                                from regulatory_report rr
                                left join comment c on rr.request_id = c.request_id
                                where rr.request_id = @request_id
                                order by c.create_date desc 
                                limit 1";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request_id);

                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            
                            string onprogress_formattedDate = "";
                            string close_formattedDate = "";

                            string tanggalString = reader.GetString(4);
                            string onprogress_date = reader.IsDBNull(8) ? "" : reader.GetString(8);
                            string close_date = reader.IsDBNull(9) ? "" : reader.GetString(9);
                            string lastuser_comment = reader.IsDBNull(10) ? "" : reader.GetString(10);

                            if (!string.IsNullOrEmpty(onprogress_date))
                            {
                                DateTime onprogress_dateTime = DateTime.Parse(onprogress_date, CultureInfo.InvariantCulture);
                                onprogress_formattedDate = onprogress_dateTime.ToString("dd MMMM yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                            }

                            if (!string.IsNullOrEmpty(close_date))
                            {
                                DateTime close_dateTime = DateTime.Parse(close_date, CultureInfo.InvariantCulture);
                                close_formattedDate = close_dateTime.ToString("dd MMMM yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                            }

                            DateTime dateTime = DateTime.Parse(tanggalString, CultureInfo.InvariantCulture);
                            string formattedDate = dateTime.ToString("dd MMMM yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                            

                            reportdata = new RegulatoryReportDetail
                            {
                                request_id = reader.GetString(0),
                                judul_report = reader.GetString(1),
                                detail_permintaan = reader.GetString(2),
                                nama_regulator = reader.GetString(3),
                                tanggal_permintaan = formattedDate,
                                document_name = reader.GetString(5),
                                status = reader.GetString(6),
                                user_login = reader.GetString(7),
                                onprogress_date = onprogress_formattedDate,
                                close_date = close_formattedDate,
                                lastcomment_user = lastuser_comment
                            };
                        }
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return reportdata;
        }

        public async Task<List<RegulatoryReportComment>> GetCommentByID(string request_id)
        {
            var commentList = new List<RegulatoryReportComment>();

            try
            {

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    string query = @"SELECT comment_id, request_id, cabang, message, create_date, user_login, document_name " +
                    "FROM comment where request_id = @request_id order by create_date asc";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request_id);

                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            string tanggalString = reader.GetString(4);

                            DateTime dateTime = DateTime.Parse(tanggalString, CultureInfo.InvariantCulture);
                            string formattedDate = dateTime.ToString("dd MMMM yyyy, HH:mm:ss", CultureInfo.InvariantCulture);

                            string documentName = reader.IsDBNull(6) ? "" : reader.GetString(6);

                            commentList.Add(new RegulatoryReportComment
                            {
                                comment_id = reader.GetString(0),
                                request_id = reader.GetString(1),
                                cabang = reader.GetString(2),
                                message = reader.GetString(3),
                                create_date = formattedDate,
                                user_login = reader.GetString(5),
                                document_name = documentName
                            });
                        }
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return commentList;
        }

        public async Task<CabangList> GetAllCabang()
        {
            var cabang = new CabangList();
            cabang.listcabang = new List<Cabang>();

            try
            {

                using var connection = new SqliteConnection(ConnectionString);
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = "SELECT wilayah_cabang_id, nama_cabang FROM wilayah_cabang order by wilayah_cabang_id asc";

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    cabang.listcabang.Add(new Cabang
                    {
                        wilayah_cabang_id = reader.GetInt32(0),
                        nama_cabang = reader.GetString(1)
                    });
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }
            

            return cabang;
        }

        public async Task<RegulatorList> GetAllRegulator()
        {
            var regulator = new RegulatorList();
            regulator.regulatorlist = new List<Regulator>();

            try
            {

                using var connection = new SqliteConnection(ConnectionString);
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = "SELECT regulator_id, nama_regulator FROM regulator order by nama_regulator asc";

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    regulator.regulatorlist.Add(new Regulator
                    {
                        regulator_id = reader.GetInt32(0),
                        nama_regulator = reader.GetString(1)
                    });
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }


            return regulator;
        }

        public async Task<bool> SaveTicketToDatabase(RegulatoryReportRequest request)
        {
            var response = false;

            try
            {

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    string query = " INSERT INTO regulatory_report (request_id,judul_request,permintaan_data,detail_permintaan,regulator,cabang_tujuan,document_name,status,create_date,user_login) " +
                        "VALUES (@request_id, @judul_request, @permintaan_data, @detail_permintaan, @regulator, @cabang_tujuan, @document_name, @status, @create_date, @user_login);";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request.request_id);
                        command.Parameters.AddWithValue("@judul_request", request.judul_report);
                        command.Parameters.AddWithValue("@permintaan_data", request.permintaandata_gabungan);
                        command.Parameters.AddWithValue("@detail_permintaan", request.detail_permintaan);
                        command.Parameters.AddWithValue("@regulator", request.regulator);
                        command.Parameters.AddWithValue("@cabang_tujuan", string.IsNullOrEmpty(request.selectedcabang_all) ? request.selectedcabang_gabungan : request.selectedcabang_all);
                        command.Parameters.AddWithValue("@document_name", request.document_name);
                        command.Parameters.AddWithValue("@status", "NEW");
                        command.Parameters.AddWithValue("@create_date", DateTime.Now);
                        command.Parameters.AddWithValue("@user_login", "user_stephanus");

                        await command.ExecuteNonQueryAsync();

                        response = true;
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return response;
        }

        public async Task<bool> SaveCommentToDatabase(CommentRequest request)
        {
            var response = false;

            try
            {

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    string query = " INSERT INTO comment (request_id,cabang,message,create_date,user_login,document_name) " +
                        "VALUES (@request_id, @cabang, @message, @create_date, @user_login, @document_name);";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request.request_id);
                        command.Parameters.AddWithValue("@cabang", "Kantor Pusat");
                        command.Parameters.AddWithValue("@message", request.message);
                        command.Parameters.AddWithValue("@create_date", DateTime.Now);
                        command.Parameters.AddWithValue("@user_login", "user_stephanus");
                        command.Parameters.AddWithValue("@document_name", string.IsNullOrEmpty(request.document_name) ? DBNull.Value : request.document_name);

                        await command.ExecuteNonQueryAsync();

                        response = true;
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return response;
        }

        public async Task<bool> SaveUpdateTikcetStatusToDatabase(string request_id)
        {
            var response = false;

            try
            {

                string query = "UPDATE regulatory_report SET status = @status, onprogress_date = @datenow " +
                                "WHERE request_id = @request_id";

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request_id);
                        command.Parameters.AddWithValue("@datenow", DateTime.Now);
                        command.Parameters.AddWithValue("@status", "On Progress");

                        await command.ExecuteNonQueryAsync();

                        response = true;
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return response;
        }

        public async Task<bool> SaveUpdateCloseTicketToDatabase(string request_id)
        {
            var response = false;

            try
            {

                string query = "UPDATE regulatory_report SET status = @status, close_date = @datenow " +
                                "WHERE request_id = @request_id";

                using (var connection = new SqliteConnection(ConnectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@request_id", request_id);
                        command.Parameters.AddWithValue("@datenow", DateTime.Now);
                        command.Parameters.AddWithValue("@status", "CLOSE");

                        await command.ExecuteNonQueryAsync();

                        response = true;
                    }
                }

            }
            catch (Exception ex)
            {

                throw ex;
            }


            return response;
        }

    }
}
