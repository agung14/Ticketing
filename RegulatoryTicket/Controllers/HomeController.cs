using CsvHelper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RegulatoryTicket.Models;
using RegulatoryTicket.Service;
using System.Diagnostics;
using System.Globalization;
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Nodes;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace RegulatoryTicket.Controllers
{
    public class HomeController : Controller
    {
        private readonly DataService _dataService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger, DataService dataService)
        {
            _dataService = dataService;
            _logger = logger;
        }

        public IActionResult ViewPdf(string fileName)
        {
            // Path file PDF di folder Document
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "Document", fileName);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            return File(fileStream, "application/pdf");
        }

        [HttpGet]
        public async Task<IActionResult> GetCabangSuggestions(string keyword)
        {
            var cabang = await _dataService.GetAllCabang();

            if (string.IsNullOrEmpty(keyword))
            {
                return Json(new List<string>());
            }

            if (cabang.listcabang.Count > 0)
            {
                var result = cabang.listcabang
                .Where(x => x.nama_cabang != null && x.nama_cabang.ToLower().Contains(keyword.ToLower()))  // Mengakses dataA
                .Select(x => x.nama_cabang)  // Mengambil hanya dataA dari setiap elemen
                .Take(30)  // Batasi max 10 suggestion
                .ToList();

                return Json(result);
            }
            else
            {
                return Json(new List<string>());
            }


        }

        public async Task<IActionResult> Index()
        {
            var regulatoryreportcount = new RegulatoryReportCount();
            var regulatoryreport_count = await _dataService.GetReportCount();

            regulatoryreportcount = regulatoryreport_count;

            return View(regulatoryreportcount);
        }

        public async Task<IActionResult> MyRequest()
        {
            #region Report List
            var regulatoryreportlist = new RegulatoryReportList();
            regulatoryreportlist.regulatoryreportlist = new List<RegulatoryReport>();
            var regulatoryreport_list = await _dataService.GetAllReport();

            regulatoryreportlist = regulatoryreport_list;
            #endregion

            var regulatorlist = new RegulatorList();
            regulatorlist.regulatorlist = new List<Regulator>();

            var regulator = await _dataService.GetAllRegulator();


            var dropdownItems = new List<SelectListItem>();
            var firstrow = new SelectListItem();
            firstrow.Text = "Select...";
            firstrow.Value = "";
            dropdownItems.Add(firstrow);

            ViewBag.RegulatorList = dropdownItems;

            if (regulator.regulatorlist.Count > 0)
            {
                foreach (var item in regulator.regulatorlist)
                {
                    var selectListItem = new SelectListItem();
                    selectListItem.Text = item.nama_regulator;
                    selectListItem.Value = item.nama_regulator;

                    dropdownItems.Add(selectListItem);
                }

                ViewBag.RegulatorList = dropdownItems;
            }


            return View(regulatoryreportlist);
            
        }

        [HttpGet]
        public async Task<IActionResult> MyRequestFilter(RegulatoryReportFilter request)
        {
            #region Report List
            var regulatoryreportlist = new RegulatoryReportList();
            regulatoryreportlist.regulatoryreportlist = new List<RegulatoryReport>();
            var regulatoryreport_list = await _dataService.GetReportbyFilter(request);

            regulatoryreportlist = regulatoryreport_list;
            #endregion

            var regulatorlist = new RegulatorList();
            regulatorlist.regulatorlist = new List<Regulator>();

            var regulator = await _dataService.GetAllRegulator();


            var dropdownItems = new List<SelectListItem>();
            var firstrow = new SelectListItem();
            firstrow.Text = "Select...";
            firstrow.Value = "";
            dropdownItems.Add(firstrow);

            ViewBag.RegulatorList = dropdownItems;

            if (regulator.regulatorlist.Count > 0)
            {
                foreach (var item in regulator.regulatorlist)
                {
                    var selectListItem = new SelectListItem();
                    selectListItem.Text = item.nama_regulator;
                    selectListItem.Value = item.nama_regulator;

                    dropdownItems.Add(selectListItem);
                }

                ViewBag.RegulatorList = dropdownItems;
            }


            return View("MyRequest", regulatoryreportlist);

        }

        public async Task<IActionResult> DetailRequest()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Detailrequest(string request_id)
        {
            var regulatoryDetail = new RegulatoryReportDetail();
            regulatoryDetail.commentlist = new List<RegulatoryReportComment>();

            var regulatoryreport_data = await _dataService.GetReportByID(request_id);
            regulatoryDetail = regulatoryreport_data;

            var regulatorycomment_data = await _dataService.GetCommentByID(request_id);
            regulatoryDetail.commentlist = regulatorycomment_data;

            if (regulatoryreport_data == null)
            {
                return NotFound();
            }

            return View("DetailRequest", regulatoryDetail); // Kirim data ke view
        }

        [HttpPost]
        public async Task<IActionResult> SubmitRegulatoryReport(RegulatoryReportRequest request)
        {
            #region Report List
            var regulatoryreportlist = new RegulatoryReportList();
            regulatoryreportlist.regulatoryreportlist = new List<RegulatoryReport>();
            
            #endregion

            #region Regulator List
            var regulatorlist = new RegulatorList();
            regulatorlist.regulatorlist = new List<Regulator>();

            var regulator = await _dataService.GetAllRegulator();


            var dropdownItems = new List<SelectListItem>();
            var firstrow = new SelectListItem();
            firstrow.Text = "Select...";
            firstrow.Value = "";
            dropdownItems.Add(firstrow);

            ViewBag.RegulatorList = dropdownItems;

            if (regulator.regulatorlist.Count > 0)
            {
                foreach (var item in regulator.regulatorlist)
                {
                    var selectListItem = new SelectListItem();
                    selectListItem.Text = item.nama_regulator;
                    selectListItem.Value = item.nama_regulator;

                    dropdownItems.Add(selectListItem);
                }

                ViewBag.RegulatorList = dropdownItems;
            }
            #endregion

            if (request.file == null || request.file.Length == 0)
            {
                var regulatoryreport = await _dataService.GetAllReport();
                regulatoryreportlist = regulatoryreport;

                ViewBag.StatusSubmit = "No file selected.";

                return View("MyRequest", regulatoryreportlist);
            }

            var generateNewID = await _dataService.GenerateNewIdAsync(request.regulator);
            request.request_id = generateNewID;

            // Buat folder Document kalau belum ada
            string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Document");
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            var filename = "pdf_pusat_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".pdf";
            // Path file sementara (untuk kompresi)
            string tempInputPath = Path.Combine(folderPath, filename);

            // Simpan file upload sementara
            using (var stream = new FileStream(tempInputPath, FileMode.Create))
            {
                await request.file.CopyToAsync(stream);
            }

            // Path file kompres akhir
            // string compressedFileName = "compressed_" + request.file.FileName;
            // string compressedFilePath = Path.Combine(folderPath, compressedFileName);

            // Kompres PDF
            // CompressPdf(tempInputPath, compressedFilePath);

            // Hapus file sementara
            // System.IO.File.Delete(tempInputPath);

            // Simpan nama file ke database
            request.document_name = filename;

            var responsesuccess = await _dataService.SaveTicketToDatabase(request);
            var regulatoryreport_list = await _dataService.GetAllReport();
            regulatoryreportlist = regulatoryreport_list;

            ViewBag.StatusSubmit = responsesuccess ? "Success" : "Failed submit data!";

            return View("MyRequest", regulatoryreportlist);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitComment(CommentRequest request)
        {

            var regulatoryDetail = new RegulatoryReportDetail();
            regulatoryDetail.commentlist = new List<RegulatoryReportComment>();


            if (request.file != null)
            {
                // Buat folder Document kalau belum ada
                string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Document");
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                var filename = "pdf_cabang_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".pdf";
                // Path file sementara (untuk kompresi)
                string tempInputPath = Path.Combine(folderPath, filename);

                // Simpan file upload sementara
                using (var stream = new FileStream(tempInputPath, FileMode.Create))
                {
                    await request.file.CopyToAsync(stream);
                }

                // Simpan nama file ke database
                request.document_name = filename;
            }

            if (string.IsNullOrEmpty(request.message))
            {
                var regulatoryreport_data_ = await _dataService.GetReportByID(request.request_id);
                regulatoryDetail = regulatoryreport_data_;
                var regulatorycomment_data_ = await _dataService.GetCommentByID(request.request_id);
                regulatoryDetail.commentlist = regulatorycomment_data_;

                ViewBag.StatusSubmit = "Tulis komentar anda!";

                return View("DetailRequest", regulatoryDetail);

            }

            var responsesuccess = await _dataService.SaveCommentToDatabase(request);
            var updateresponsesuccess = await _dataService.SaveUpdateTikcetStatusToDatabase(request.request_id);

            var regulatoryreport_data = await _dataService.GetReportByID(request.request_id);
            regulatoryDetail = regulatoryreport_data;
            var regulatorycomment_data = await _dataService.GetCommentByID(request.request_id);
            regulatoryDetail.commentlist = regulatorycomment_data;


            return View("DetailRequest", regulatoryDetail);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitCloseTicket(CloseTicketRequest request)
        {
            var regulatoryDetail = new RegulatoryReportDetail();
            regulatoryDetail.commentlist = new List<RegulatoryReportComment>();


            var updateresponsesuccess = await _dataService.SaveUpdateCloseTicketToDatabase(request.request_id);

            var regulatoryreport_data = await _dataService.GetReportByID(request.request_id);
            regulatoryDetail = regulatoryreport_data;
            var regulatorycomment_data = await _dataService.GetCommentByID(request.request_id);
            regulatoryDetail.commentlist = regulatorycomment_data;


            return View("DetailRequest", regulatoryDetail);
        }

        private void CompressPdf(string inputFile, string outputFile)
        {
            string gsPath = "gs"; // Pastikan Ghostscript ada di PATH

            string arguments = $"-sDEVICE=pdfwrite -dCompatibilityLevel=1.4 " +
                                "-dPDFSETTINGS=/screen " +
                                "-dNOPAUSE -dQUIET -dBATCH " +
                                $"-sOutputFile=\"{outputFile}\" \"{inputFile}\"";

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = gsPath,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };

            process.Start();
            process.WaitForExit();
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
