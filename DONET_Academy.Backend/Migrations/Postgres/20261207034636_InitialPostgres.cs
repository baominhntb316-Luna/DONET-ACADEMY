using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DONET_Academy.Backend.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MoTa = table.Column<string>(type: "text", nullable: true),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BaoCaoDoanhThuAdmin",
                columns: table => new
                {
                    MaBaoCao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Thang = table.Column<int>(type: "integer", nullable: false),
                    Nam = table.Column<int>(type: "integer", nullable: false),
                    TongDoanhThu = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    DoanhThuSan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    DoanhThuGiaoVien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCaoDoanhThuAdmin", x => x.MaBaoCao);
                });

            migrationBuilder.CreateTable(
                name: "CapDo",
                columns: table => new
                {
                    MaCapDo = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenCapDo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DiemXPToiThieu = table.Column<int>(type: "integer", nullable: false),
                    IconHuyHieu = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CapDo", x => x.MaCapDo);
                });

            migrationBuilder.CreateTable(
                name: "CauHinhHeThong",
                columns: table => new
                {
                    MaCauHinh = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Khoa = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GiaTri = table.Column<string>(type: "text", nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhHeThong", x => x.MaCauHinh);
                });

            migrationBuilder.CreateTable(
                name: "CauHoi",
                columns: table => new
                {
                    MaCauHoi = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubjectId = table.Column<int>(type: "integer", nullable: true),
                    OwnerTeacherId = table.Column<int>(type: "integer", nullable: true),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    HinhAnh = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MucDo = table.Column<int>(type: "integer", nullable: false),
                    Archived = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    GiaiThichChiTiet = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHoi", x => x.MaCauHoi);
                });

            migrationBuilder.CreateTable(
                name: "ChinhSachHoaHong",
                columns: table => new
                {
                    MaChinhSachHoaHong = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenChinhSach = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TiLeSanNhan = table.Column<double>(type: "double precision", nullable: false),
                    NgayApDung = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HieuLucDen = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    HieuLuc = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChinhSachHoaHong", x => x.MaChinhSachHoaHong);
                });

            migrationBuilder.CreateTable(
                name: "ChinhSachHuy",
                columns: table => new
                {
                    MaChinhSachHuy = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenChinhSach = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SoGioTruocBuoiHoc = table.Column<int>(type: "integer", nullable: false),
                    TiLeHoanTien = table.Column<double>(type: "double precision", nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    HieuLucTu = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChinhSachHuy", x => x.MaChinhSachHuy);
                });

            migrationBuilder.CreateTable(
                name: "GoiPremium",
                columns: table => new
                {
                    MaGoiPremium = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenGoi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GiaThang = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoNgay = table.Column<int>(type: "integer", nullable: false),
                    MoTa = table.Column<string>(type: "text", nullable: true),
                    UuDai = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoiPremium", x => x.MaGoiPremium);
                });

            migrationBuilder.CreateTable(
                name: "KhoiLop",
                columns: table => new
                {
                    MaKhoiLop = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenKhoi = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoiLop", x => x.MaKhoiLop);
                });

            migrationBuilder.CreateTable(
                name: "MauNhiemVu",
                columns: table => new
                {
                    MaMauNhiemVu = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenNhiemVu = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MoTa = table.Column<string>(type: "text", nullable: true),
                    Condition = table.Column<string>(type: "text", nullable: true),
                    PhanThuongXP = table.Column<int>(type: "integer", nullable: false),
                    Target = table.Column<int>(type: "integer", nullable: false),
                    IconName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MauNhiemVu", x => x.MaMauNhiemVu);
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoan",
                columns: table => new
                {
                    MaTaiKhoan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenDangNhap = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MatKhauHash = table.Column<string>(type: "text", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false),
                    LyDoKhoa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoan", x => x.MaTaiKhoan);
                });

            migrationBuilder.CreateTable(
                name: "VaiTro",
                columns: table => new
                {
                    MaVaiTro = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenVaiTro = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro", x => x.MaVaiTro);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DapAn",
                columns: table => new
                {
                    MaDapAn = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaCauHoi = table.Column<int>(type: "integer", nullable: false),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    LaDapAnDung = table.Column<bool>(type: "boolean", nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DapAn", x => x.MaDapAn);
                    table.ForeignKey(
                        name: "FK_DapAn_CauHoi_MaCauHoi",
                        column: x => x.MaCauHoi,
                        principalTable: "CauHoi",
                        principalColumn: "MaCauHoi");
                });

            migrationBuilder.CreateTable(
                name: "MonHoc",
                columns: table => new
                {
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenMonHoc = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    MaKhoiLop = table.Column<int>(type: "integer", nullable: true),
                    IconName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    NhomMon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonHoc", x => x.MaMonHoc);
                    table.ForeignKey(
                        name: "FK_MonHoc_KhoiLop_MaKhoiLop",
                        column: x => x.MaKhoiLop,
                        principalTable: "KhoiLop",
                        principalColumn: "MaKhoiLop",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NhiemVuNgay",
                columns: table => new
                {
                    MaNhiemVuNgay = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaMauNhiemVu = table.Column<int>(type: "integer", nullable: false),
                    NgayApDung = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ScheduledName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Condition = table.Column<string>(type: "text", nullable: true),
                    Reward = table.Column<int>(type: "integer", nullable: false),
                    SoLuongYeuCau = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhiemVuNgay", x => x.MaNhiemVuNgay);
                    table.ForeignKey(
                        name: "FK_NhiemVuNgay_MauNhiemVu_MaMauNhiemVu",
                        column: x => x.MaMauNhiemVu,
                        principalTable: "MauNhiemVu",
                        principalColumn: "MaMauNhiemVu");
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaTaiKhoan = table.Column<int>(type: "integer", nullable: false),
                    HoTen = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SoDienThoai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AnhDaiDien = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NgaySinh = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GioiTinh = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    DiaChi = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    Timezone = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.MaNguoiDung);
                    table.ForeignKey(
                        name: "FK_NguoiDung_TaiKhoan_MaTaiKhoan",
                        column: x => x.MaTaiKhoan,
                        principalTable: "TaiKhoan",
                        principalColumn: "MaTaiKhoan",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoan_VaiTro",
                columns: table => new
                {
                    MaTaiKhoan = table.Column<int>(type: "integer", nullable: false),
                    MaVaiTro = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoan_VaiTro", x => new { x.MaTaiKhoan, x.MaVaiTro });
                    table.ForeignKey(
                        name: "FK_TaiKhoan_VaiTro_TaiKhoan_MaTaiKhoan",
                        column: x => x.MaTaiKhoan,
                        principalTable: "TaiKhoan",
                        principalColumn: "MaTaiKhoan",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaiKhoan_VaiTro_VaiTro_MaVaiTro",
                        column: x => x.MaVaiTro,
                        principalTable: "VaiTro",
                        principalColumn: "MaVaiTro",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BoDe",
                columns: table => new
                {
                    MaBoDe = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TieuDe = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    ThoiGianLamBaiPhut = table.Column<int>(type: "integer", nullable: false),
                    SoCauHoi = table.Column<int>(type: "integer", nullable: false),
                    DiemToiDa = table.Column<double>(type: "double precision", nullable: false),
                    DaXuatBan = table.Column<bool>(type: "boolean", nullable: false),
                    OwnerTeacherId = table.Column<int>(type: "integer", nullable: true),
                    PublishedPaper = table.Column<string>(type: "text", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoDe", x => x.MaBoDe);
                    table.ForeignKey(
                        name: "FK_BoDe_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc");
                });

            migrationBuilder.CreateTable(
                name: "KhoaHocTriThuc",
                columns: table => new
                {
                    MaKhoaHoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenKhoaHoc = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "text", nullable: true),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    MaKhoiLop = table.Column<int>(type: "integer", nullable: true),
                    GiaTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    HinhAnh = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DaPhatHanh = table.Column<bool>(type: "boolean", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoaHocTriThuc", x => x.MaKhoaHoc);
                    table.ForeignKey(
                        name: "FK_KhoaHocTriThuc_KhoiLop_MaKhoiLop",
                        column: x => x.MaKhoiLop,
                        principalTable: "KhoiLop",
                        principalColumn: "MaKhoiLop",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KhoaHocTriThuc_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    HoTen = table.Column<string>(type: "text", nullable: true),
                    AnhDaiDien = table.Column<string>(type: "text", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BaiDang",
                columns: table => new
                {
                    MaBaiDang = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    TieuDe = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    NgayDang = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LuotXem = table.Column<int>(type: "integer", nullable: false),
                    DiemVote = table.Column<int>(type: "integer", nullable: false),
                    DaXoaAn = table.Column<bool>(type: "boolean", nullable: false),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiDang", x => x.MaBaiDang);
                    table.ForeignKey(
                        name: "FK_BaiDang_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BaoCaoViPham",
                columns: table => new
                {
                    MaBaoCao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDungBaoCao = table.Column<int>(type: "integer", nullable: false),
                    LoaiDoiTuong = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MaDoiTuong = table.Column<int>(type: "integer", nullable: false),
                    LyDo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    AdminXuLy = table.Column<int>(type: "integer", nullable: true),
                    GhiChuXuLy = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DaXuLy = table.Column<bool>(type: "boolean", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCaoViPham", x => x.MaBaoCao);
                    table.ForeignKey(
                        name: "FK_BaoCaoViPham_NguoiDung_AdminXuLy",
                        column: x => x.AdminXuLy,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BaoCaoViPham_NguoiDung_MaNguoiDungBaoCao",
                        column: x => x.MaNguoiDungBaoCao,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HoSoGiaoVien",
                columns: table => new
                {
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    GioiThieu = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    BangCapChungChi = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SoNamKinhNghiem = table.Column<int>(type: "integer", nullable: false),
                    DanhGiaTB = table.Column<double>(type: "double precision", nullable: false),
                    TrangThaiDuyet = table.Column<int>(type: "integer", nullable: false),
                    LyDoTuChoi = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UrlHoSo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NgayDuocThiLai = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NguoiDuyet = table.Column<int>(type: "integer", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoSoGiaoVien", x => x.MaHoSoGiaoVien);
                    table.ForeignKey(
                        name: "FK_HoSoGiaoVien_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HoSoGiaoVien_NguoiDung_NguoiDuyet",
                        column: x => x.NguoiDuyet,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HoSoHocSinh",
                columns: table => new
                {
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    MaKhoiLop = table.Column<int>(type: "integer", nullable: true),
                    DiemXP = table.Column<int>(type: "integer", nullable: false),
                    SoNgayHocLienTiep = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true),
                    MaCapDo = table.Column<int>(type: "integer", nullable: true),
                    MaGoiPremium = table.Column<int>(type: "integer", nullable: true),
                    NgayHetHanPremium = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoSoHocSinh", x => x.MaHoSoHocSinh);
                    table.ForeignKey(
                        name: "FK_HoSoHocSinh_CapDo_MaCapDo",
                        column: x => x.MaCapDo,
                        principalTable: "CapDo",
                        principalColumn: "MaCapDo");
                    table.ForeignKey(
                        name: "FK_HoSoHocSinh_GoiPremium_MaGoiPremium",
                        column: x => x.MaGoiPremium,
                        principalTable: "GoiPremium",
                        principalColumn: "MaGoiPremium",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoHocSinh_KhoiLop_MaKhoiLop",
                        column: x => x.MaKhoiLop,
                        principalTable: "KhoiLop",
                        principalColumn: "MaKhoiLop",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoHocSinh_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThongBao",
                columns: table => new
                {
                    MaThongBao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    TieuDe = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    LinkLienKet = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    DaDoc = table.Column<bool>(type: "boolean", nullable: false),
                    NgayGui = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBao", x => x.MaThongBao);
                    table.ForeignKey(
                        name: "FK_ThongBao_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ToHopMon",
                columns: table => new
                {
                    MaToHopMon = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenToHop = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    Loai = table.Column<int>(type: "integer", nullable: false),
                    MaNguoiTao = table.Column<int>(type: "integer", nullable: true),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ToHopMon", x => x.MaToHopMon);
                    table.ForeignKey(
                        name: "FK_ToHopMon_NguoiDung_MaNguoiTao",
                        column: x => x.MaNguoiTao,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViTien",
                columns: table => new
                {
                    MaViTien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    SoDuKhaDung = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoDuDongBang = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViTien", x => x.MaViTien);
                    table.ForeignKey(
                        name: "FK_ViTien_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietDe",
                columns: table => new
                {
                    MaChiTietDe = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaBoDe = table.Column<int>(type: "integer", nullable: false),
                    MaCauHoi = table.Column<int>(type: "integer", nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false),
                    DiemCau = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietDe", x => x.MaChiTietDe);
                    table.ForeignKey(
                        name: "FK_ChiTietDe_BoDe_MaBoDe",
                        column: x => x.MaBoDe,
                        principalTable: "BoDe",
                        principalColumn: "MaBoDe");
                    table.ForeignKey(
                        name: "FK_ChiTietDe_CauHoi_MaCauHoi",
                        column: x => x.MaCauHoi,
                        principalTable: "CauHoi",
                        principalColumn: "MaCauHoi");
                });

            migrationBuilder.CreateTable(
                name: "ChuongHoc",
                columns: table => new
                {
                    MaChuongHoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaKhoaHoc = table.Column<int>(type: "integer", nullable: false),
                    TenChuong = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChuongHoc", x => x.MaChuongHoc);
                    table.ForeignKey(
                        name: "FK_ChuongHoc_KhoaHocTriThuc_MaKhoaHoc",
                        column: x => x.MaKhoaHoc,
                        principalTable: "KhoaHocTriThuc",
                        principalColumn: "MaKhoaHoc",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    RoleId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BinhLuan",
                columns: table => new
                {
                    MaBinhLuan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaBaiDang = table.Column<int>(type: "integer", nullable: false),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    NgayBinhLuan = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DaXoaAn = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BinhLuan", x => x.MaBinhLuan);
                    table.ForeignKey(
                        name: "FK_BinhLuan_BaiDang_MaBaiDang",
                        column: x => x.MaBaiDang,
                        principalTable: "BaiDang",
                        principalColumn: "MaBaiDang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BinhLuan_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Vote",
                columns: table => new
                {
                    MaBaiDang = table.Column<int>(type: "integer", nullable: false),
                    MaNguoiDung = table.Column<int>(type: "integer", nullable: false),
                    DiemVote = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vote", x => new { x.MaBaiDang, x.MaNguoiDung });
                    table.ForeignKey(
                        name: "FK_Vote_BaiDang_MaBaiDang",
                        column: x => x.MaBaiDang,
                        principalTable: "BaiDang",
                        principalColumn: "MaBaiDang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vote_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BaiTapGiao",
                columns: table => new
                {
                    MaBaiTapGiao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    AssignedPaper = table.Column<string>(type: "text", nullable: true),
                    MaBoDe = table.Column<int>(type: "integer", nullable: true),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    TieuDe = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HanNop = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GhiChu = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiTapGiao", x => x.MaBaiTapGiao);
                    table.ForeignKey(
                        name: "FK_BaiTapGiao_BoDe_MaBoDe",
                        column: x => x.MaBoDe,
                        principalTable: "BoDe",
                        principalColumn: "MaBoDe");
                    table.ForeignKey(
                        name: "FK_BaiTapGiao_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien");
                    table.ForeignKey(
                        name: "FK_BaiTapGiao_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc");
                });

            migrationBuilder.CreateTable(
                name: "BaoCaoDoanhThuGiaoVien",
                columns: table => new
                {
                    MaBaoCao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    Thang = table.Column<int>(type: "integer", nullable: false),
                    Nam = table.Column<int>(type: "integer", nullable: false),
                    TongThuNhap = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoBuoiDay = table.Column<int>(type: "integer", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCaoDoanhThuGiaoVien", x => x.MaBaoCao);
                    table.ForeignKey(
                        name: "FK_BaoCaoDoanhThuGiaoVien_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiaoVien_MonHoc",
                columns: table => new
                {
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    GiaTienMoiGio = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TrinhDo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    TrangThaiDuyet = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoVien_MonHoc", x => new { x.MaHoSoGiaoVien, x.MaMonHoc });
                    table.ForeignKey(
                        name: "FK_GiaoVien_MonHoc_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GiaoVien_MonHoc_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LichRanhGiaoVien",
                columns: table => new
                {
                    MaLichRanh = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    ThoiGianBatDau = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ThoiGianKetThuc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GiaTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichRanhGiaoVien", x => x.MaLichRanh);
                    table.ForeignKey(
                        name: "FK_LichRanhGiaoVien_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichRanhGiaoVien_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoanNhanTien",
                columns: table => new
                {
                    MaTaiKhoanNhanTien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    TenNganHang = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SoTaiKhoan = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderToken = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    TenChuTaiKhoan = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ChiNhanh = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    MacDinh = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoanNhanTien", x => x.MaTaiKhoanNhanTien);
                    table.ForeignKey(
                        name: "FK_TaiKhoanNhanTien_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BaiLam",
                columns: table => new
                {
                    MaBaiLam = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaBoDe = table.Column<int>(type: "integer", nullable: false),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    ThoiGianBatDau = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ThoiGianNop = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TongDiem = table.Column<double>(type: "double precision", nullable: false),
                    SoCauDung = table.Column<int>(type: "integer", nullable: false),
                    DaNop = table.Column<bool>(type: "boolean", nullable: false),
                    Expired = table.Column<bool>(type: "boolean", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssignmentId = table.Column<int>(type: "integer", nullable: true),
                    Paper = table.Column<string>(type: "text", nullable: true),
                    DraftAnswers = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiLam", x => x.MaBaiLam);
                    table.ForeignKey(
                        name: "FK_BaiLam_BoDe_MaBoDe",
                        column: x => x.MaBoDe,
                        principalTable: "BoDe",
                        principalColumn: "MaBoDe");
                    table.ForeignKey(
                        name: "FK_BaiLam_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh");
                });

            migrationBuilder.CreateTable(
                name: "DangKyKhoaHoc",
                columns: table => new
                {
                    MaDangKy = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaKhoaHoc = table.Column<int>(type: "integer", nullable: false),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    NgayDangKy = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SoTienThanhToan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DangKyKhoaHoc", x => x.MaDangKy);
                    table.ForeignKey(
                        name: "FK_DangKyKhoaHoc_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DangKyKhoaHoc_KhoaHocTriThuc_MaKhoaHoc",
                        column: x => x.MaKhoaHoc,
                        principalTable: "KhoaHocTriThuc",
                        principalColumn: "MaKhoaHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KhoaHocYeuThich",
                columns: table => new
                {
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaKhoaHoc = table.Column<int>(type: "integer", nullable: false),
                    NgayLuu = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoaHocYeuThich", x => new { x.MaHoSoHocSinh, x.MaKhoaHoc });
                    table.ForeignKey(
                        name: "FK_KhoaHocYeuThich_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KhoaHocYeuThich_KhoaHocTriThuc_MaKhoaHoc",
                        column: x => x.MaKhoaHoc,
                        principalTable: "KhoaHocTriThuc",
                        principalColumn: "MaKhoaHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MissionContribution",
                columns: table => new
                {
                    MissionId = table.Column<int>(type: "integer", nullable: false),
                    StudentId = table.Column<int>(type: "integer", nullable: false),
                    SourceId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MissionContribution", x => new { x.MissionId, x.StudentId, x.SourceId });
                    table.ForeignKey(
                        name: "FK_MissionContribution_HoSoHocSinh_StudentId",
                        column: x => x.StudentId,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh");
                    table.ForeignKey(
                        name: "FK_MissionContribution_NhiemVuNgay_MissionId",
                        column: x => x.MissionId,
                        principalTable: "NhiemVuNgay",
                        principalColumn: "MaNhiemVuNgay",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuotaAI",
                columns: table => new
                {
                    MaQuotaAI = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    SoLuotToiDaNgay = table.Column<int>(type: "integer", nullable: false),
                    SoLuotDaDung = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true),
                    NgayReset = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotaAI", x => x.MaQuotaAI);
                    table.ForeignKey(
                        name: "FK_QuotaAI_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TheoDoi",
                columns: table => new
                {
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    NgayTheoDoi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TheoDoi", x => new { x.MaHoSoHocSinh, x.MaHoSoGiaoVien });
                    table.ForeignKey(
                        name: "FK_TheoDoi_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TheoDoi_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TienDoNhiemVu",
                columns: table => new
                {
                    MaTienDoNhiemVu = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaNhiemVuNgay = table.Column<int>(type: "integer", nullable: false),
                    TienDoHienTai = table.Column<int>(type: "integer", nullable: false),
                    DaHoanThanh = table.Column<bool>(type: "boolean", nullable: false),
                    DaNhanThuong = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TienDoNhiemVu", x => x.MaTienDoNhiemVu);
                    table.ForeignKey(
                        name: "FK_TienDoNhiemVu_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh");
                    table.ForeignKey(
                        name: "FK_TienDoNhiemVu_NhiemVuNgay_MaNhiemVuNgay",
                        column: x => x.MaNhiemVuNgay,
                        principalTable: "NhiemVuNgay",
                        principalColumn: "MaNhiemVuNgay");
                });

            migrationBuilder.CreateTable(
                name: "HocSinh_ToHop",
                columns: table => new
                {
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaToHopMon = table.Column<int>(type: "integer", nullable: false),
                    NgayChon = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LaToHopChinh = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HocSinh_ToHop", x => new { x.MaHoSoHocSinh, x.MaToHopMon });
                    table.ForeignKey(
                        name: "FK_HocSinh_ToHop_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HocSinh_ToHop_ToHopMon_MaToHopMon",
                        column: x => x.MaToHopMon,
                        principalTable: "ToHopMon",
                        principalColumn: "MaToHopMon",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ToHop_MonHoc",
                columns: table => new
                {
                    MaToHopMon = table.Column<int>(type: "integer", nullable: false),
                    MaMonHoc = table.Column<int>(type: "integer", nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ToHop_MonHoc", x => new { x.MaToHopMon, x.MaMonHoc });
                    table.ForeignKey(
                        name: "FK_ToHop_MonHoc_MonHoc_MaMonHoc",
                        column: x => x.MaMonHoc,
                        principalTable: "MonHoc",
                        principalColumn: "MaMonHoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ToHop_MonHoc_ToHopMon_MaToHopMon",
                        column: x => x.MaToHopMon,
                        principalTable: "ToHopMon",
                        principalColumn: "MaToHopMon",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GiaoDichThanhToan",
                columns: table => new
                {
                    MaGiaoDichThanhToan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaViTien = table.Column<int>(type: "integer", nullable: false),
                    MaGiaoDichNgoai = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PhuongThuc = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoDichThanhToan", x => x.MaGiaoDichThanhToan);
                    table.ForeignKey(
                        name: "FK_GiaoDichThanhToan_ViTien_MaViTien",
                        column: x => x.MaViTien,
                        principalTable: "ViTien",
                        principalColumn: "MaViTien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiaoDichVi",
                columns: table => new
                {
                    MaGiaoDichVi = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaViTien = table.Column<int>(type: "integer", nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoDuTruoc = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoDuSau = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    LoaiGiaoDich = table.Column<int>(type: "integer", nullable: false),
                    MoTa = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoDichVi", x => x.MaGiaoDichVi);
                    table.ForeignKey(
                        name: "FK_GiaoDichVi_ViTien_MaViTien",
                        column: x => x.MaViTien,
                        principalTable: "ViTien",
                        principalColumn: "MaViTien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BaiHoc",
                columns: table => new
                {
                    MaBaiHoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaChuongHoc = table.Column<int>(type: "integer", nullable: false),
                    TieuDe = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    VideoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NoiDung = table.Column<string>(type: "text", nullable: true),
                    ThoiLuongPhut = table.Column<int>(type: "integer", nullable: false),
                    ThuTu = table.Column<int>(type: "integer", nullable: false),
                    MienPhiXemTruoc = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiHoc", x => x.MaBaiHoc);
                    table.ForeignKey(
                        name: "FK_BaiHoc_ChuongHoc_MaChuongHoc",
                        column: x => x.MaChuongHoc,
                        principalTable: "ChuongHoc",
                        principalColumn: "MaChuongHoc",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssignmentRecipient",
                columns: table => new
                {
                    AssignmentId = table.Column<int>(type: "integer", nullable: false),
                    StudentId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentRecipient", x => new { x.AssignmentId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_AssignmentRecipient_BaiTapGiao_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "BaiTapGiao",
                        principalColumn: "MaBaiTapGiao",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssignmentRecipient_HoSoHocSinh_StudentId",
                        column: x => x.StudentId,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh");
                });

            migrationBuilder.CreateTable(
                name: "DatLich",
                columns: table => new
                {
                    MaDatLich = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaLichRanh = table.Column<int>(type: "integer", nullable: false),
                    MaChinhSachHuy = table.Column<int>(type: "integer", nullable: true),
                    ThoiGianDat = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GiaTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    NguoiHuy = table.Column<int>(type: "integer", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatLich", x => x.MaDatLich);
                    table.ForeignKey(
                        name: "FK_DatLich_ChinhSachHuy_MaChinhSachHuy",
                        column: x => x.MaChinhSachHuy,
                        principalTable: "ChinhSachHuy",
                        principalColumn: "MaChinhSachHuy",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatLich_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatLich_LichRanhGiaoVien_MaLichRanh",
                        column: x => x.MaLichRanh,
                        principalTable: "LichRanhGiaoVien",
                        principalColumn: "MaLichRanh",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatLich_NguoiDung_NguoiHuy",
                        column: x => x.NguoiHuy,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LenhRutTien",
                columns: table => new
                {
                    MaLenhRut = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoGiaoVien = table.Column<int>(type: "integer", nullable: false),
                    MaTaiKhoanNhanTien = table.Column<int>(type: "integer", nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayYeuCau = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AdminXuLy = table.Column<int>(type: "integer", nullable: true),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true),
                    GhiChu = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LenhRutTien", x => x.MaLenhRut);
                    table.ForeignKey(
                        name: "FK_LenhRutTien_HoSoGiaoVien_MaHoSoGiaoVien",
                        column: x => x.MaHoSoGiaoVien,
                        principalTable: "HoSoGiaoVien",
                        principalColumn: "MaHoSoGiaoVien",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LenhRutTien_NguoiDung_AdminXuLy",
                        column: x => x.AdminXuLy,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LenhRutTien_TaiKhoanNhanTien_MaTaiKhoanNhanTien",
                        column: x => x.MaTaiKhoanNhanTien,
                        principalTable: "TaiKhoanNhanTien",
                        principalColumn: "MaTaiKhoanNhanTien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietBaiLam",
                columns: table => new
                {
                    MaChiTietBaiLam = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaBaiLam = table.Column<int>(type: "integer", nullable: false),
                    MaCauHoi = table.Column<int>(type: "integer", nullable: false),
                    MaDapAnChon = table.Column<int>(type: "integer", nullable: true),
                    DungSai = table.Column<bool>(type: "boolean", nullable: false),
                    DiemDatDuoc = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietBaiLam", x => x.MaChiTietBaiLam);
                    table.ForeignKey(
                        name: "FK_ChiTietBaiLam_BaiLam_MaBaiLam",
                        column: x => x.MaBaiLam,
                        principalTable: "BaiLam",
                        principalColumn: "MaBaiLam");
                    table.ForeignKey(
                        name: "FK_ChiTietBaiLam_CauHoi_MaCauHoi",
                        column: x => x.MaCauHoi,
                        principalTable: "CauHoi",
                        principalColumn: "MaCauHoi");
                    table.ForeignKey(
                        name: "FK_ChiTietBaiLam_DapAn_MaDapAnChon",
                        column: x => x.MaDapAnChon,
                        principalTable: "DapAn",
                        principalColumn: "MaDapAn");
                });

            migrationBuilder.CreateTable(
                name: "NopBaiTap",
                columns: table => new
                {
                    MaNopBaiTap = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaBaiTapGiao = table.Column<int>(type: "integer", nullable: false),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaBaiLam = table.Column<int>(type: "integer", nullable: true),
                    NgayNop = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DiemSo = table.Column<double>(type: "double precision", nullable: true),
                    Essay = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    NhanXetGiaoVien = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NopBaiTap", x => x.MaNopBaiTap);
                    table.ForeignKey(
                        name: "FK_NopBaiTap_BaiLam_MaBaiLam",
                        column: x => x.MaBaiLam,
                        principalTable: "BaiLam",
                        principalColumn: "MaBaiLam");
                    table.ForeignKey(
                        name: "FK_NopBaiTap_BaiTapGiao_MaBaiTapGiao",
                        column: x => x.MaBaiTapGiao,
                        principalTable: "BaiTapGiao",
                        principalColumn: "MaBaiTapGiao");
                    table.ForeignKey(
                        name: "FK_NopBaiTap_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh");
                });

            migrationBuilder.CreateTable(
                name: "TienDoBaiHoc",
                columns: table => new
                {
                    MaTienDo = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaHoSoHocSinh = table.Column<int>(type: "integer", nullable: false),
                    MaBaiHoc = table.Column<int>(type: "integer", nullable: false),
                    DaHoanThanh = table.Column<bool>(type: "boolean", nullable: false),
                    ThoiGianHocGiay = table.Column<int>(type: "integer", nullable: false),
                    NgayHoanThanhLanDau = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NgayCapNhat = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TienDoBaiHoc", x => x.MaTienDo);
                    table.ForeignKey(
                        name: "FK_TienDoBaiHoc_BaiHoc_MaBaiHoc",
                        column: x => x.MaBaiHoc,
                        principalTable: "BaiHoc",
                        principalColumn: "MaBaiHoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TienDoBaiHoc_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DanhGia",
                columns: table => new
                {
                    MaDanhGia = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaDatLich = table.Column<int>(type: "integer", nullable: false),
                    SoSao = table.Column<int>(type: "integer", nullable: false),
                    BinhLuan = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    NgayDanhGia = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhGia", x => x.MaDanhGia);
                    table.ForeignKey(
                        name: "FK_DanhGia_DatLich_MaDatLich",
                        column: x => x.MaDatLich,
                        principalTable: "DatLich",
                        principalColumn: "MaDatLich",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KhoanTamGiu",
                columns: table => new
                {
                    MaKhoanTamGiu = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaDatLich = table.Column<int>(type: "integer", nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayGiu = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DaGiaiPhong = table.Column<bool>(type: "boolean", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoanTamGiu", x => x.MaKhoanTamGiu);
                    table.ForeignKey(
                        name: "FK_KhoanTamGiu_DatLich_MaDatLich",
                        column: x => x.MaDatLich,
                        principalTable: "DatLich",
                        principalColumn: "MaDatLich",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhienHoc1V1",
                columns: table => new
                {
                    MaPhienHoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaDatLich = table.Column<int>(type: "integer", nullable: false),
                    MaPhong = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LinkPhongHoc = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    GioVaoHocSinh = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GioVaoGiaoVien = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ThoiGianVaoThucTe = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    KetThucThucTe = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    DaHoanThanhNghiemThu = table.Column<bool>(type: "boolean", nullable: false),
                    GhiChuBuoiHoc = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhienHoc1V1", x => x.MaPhienHoc);
                    table.ForeignKey(
                        name: "FK_PhienHoc1V1_DatLich_MaDatLich",
                        column: x => x.MaDatLich,
                        principalTable: "DatLich",
                        principalColumn: "MaDatLich",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YeuCauHuyBuoi",
                columns: table => new
                {
                    MaYeuCauHuy = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaDatLich = table.Column<int>(type: "integer", nullable: false),
                    MaNguoiDungHuy = table.Column<int>(type: "integer", nullable: false),
                    ThoiGianHuy = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LyDoHuy = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SoTienDuocHoan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    DungHan = table.Column<bool>(type: "boolean", nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    NguoiDuyet = table.Column<int>(type: "integer", nullable: true),
                    DaDuyet = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauHuyBuoi", x => x.MaYeuCauHuy);
                    table.ForeignKey(
                        name: "FK_YeuCauHuyBuoi_DatLich_MaDatLich",
                        column: x => x.MaDatLich,
                        principalTable: "DatLich",
                        principalColumn: "MaDatLich",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YeuCauHuyBuoi_NguoiDung_MaNguoiDungHuy",
                        column: x => x.MaNguoiDungHuy,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YeuCauHuyBuoi_NguoiDung_NguoiDuyet",
                        column: x => x.NguoiDuyet,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhanChiaDoanhThu",
                columns: table => new
                {
                    MaPhanChia = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaKhoanTamGiu = table.Column<int>(type: "integer", nullable: false),
                    MaChinhSachHoaHong = table.Column<int>(type: "integer", nullable: true),
                    TongTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TienGiaoVienNhan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TienSanNhan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    TiLeHoaHong = table.Column<double>(type: "double precision", nullable: false),
                    NgayQuyetToan = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhanChiaDoanhThu", x => x.MaPhanChia);
                    table.ForeignKey(
                        name: "FK_PhanChiaDoanhThu_ChinhSachHoaHong_MaChinhSachHoaHong",
                        column: x => x.MaChinhSachHoaHong,
                        principalTable: "ChinhSachHoaHong",
                        principalColumn: "MaChinhSachHoaHong",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhanChiaDoanhThu_KhoanTamGiu_MaKhoanTamGiu",
                        column: x => x.MaKhoanTamGiu,
                        principalTable: "KhoanTamGiu",
                        principalColumn: "MaKhoanTamGiu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HoanTien",
                columns: table => new
                {
                    MaHoanTien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaYeuCauHuy = table.Column<int>(type: "integer", nullable: false),
                    MaGiaoDichVi = table.Column<int>(type: "integer", nullable: true),
                    SoTienHoan = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    NgayHoanTien = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoanTien", x => x.MaHoanTien);
                    table.ForeignKey(
                        name: "FK_HoanTien_GiaoDichVi_MaGiaoDichVi",
                        column: x => x.MaGiaoDichVi,
                        principalTable: "GiaoDichVi",
                        principalColumn: "MaGiaoDichVi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoanTien_YeuCauHuyBuoi_MaYeuCauHuy",
                        column: x => x.MaYeuCauHuy,
                        principalTable: "YeuCauHuyBuoi",
                        principalColumn: "MaYeuCauHuy",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_MaNguoiDung",
                table: "AspNetUsers",
                column: "MaNguoiDung",
                unique: true,
                filter: "\"MaNguoiDung\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentRecipient_StudentId",
                table: "AssignmentRecipient",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_BaiDang_DaXoaAn_NgayDang",
                table: "BaiDang",
                columns: new[] { "DaXoaAn", "NgayDang" });

            migrationBuilder.CreateIndex(
                name: "IX_BaiDang_MaNguoiDung",
                table: "BaiDang",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_BaiHoc_MaChuongHoc_ThuTu",
                table: "BaiHoc",
                columns: new[] { "MaChuongHoc", "ThuTu" });

            migrationBuilder.CreateIndex(
                name: "IX_BaiLam_MaBoDe",
                table: "BaiLam",
                column: "MaBoDe");

            migrationBuilder.CreateIndex(
                name: "IX_BaiLam_MaHoSoHocSinh_AssignmentId",
                table: "BaiLam",
                columns: new[] { "MaHoSoHocSinh", "AssignmentId" },
                unique: true,
                filter: "\"AssignmentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BaiLam_MaHoSoHocSinh_MaBoDe",
                table: "BaiLam",
                columns: new[] { "MaHoSoHocSinh", "MaBoDe" },
                unique: true,
                filter: "\"AssignmentId\" IS NULL AND \"ExpiresUtc\" IS NOT NULL AND NOT \"DaNop\" AND NOT \"Expired\"");

            migrationBuilder.CreateIndex(
                name: "IX_BaiTapGiao_MaBoDe",
                table: "BaiTapGiao",
                column: "MaBoDe");

            migrationBuilder.CreateIndex(
                name: "IX_BaiTapGiao_MaHoSoGiaoVien",
                table: "BaiTapGiao",
                column: "MaHoSoGiaoVien");

            migrationBuilder.CreateIndex(
                name: "IX_BaiTapGiao_MaMonHoc",
                table: "BaiTapGiao",
                column: "MaMonHoc");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoDoanhThuAdmin_Thang_Nam",
                table: "BaoCaoDoanhThuAdmin",
                columns: new[] { "Thang", "Nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoDoanhThuGiaoVien_MaHoSoGiaoVien_Thang_Nam",
                table: "BaoCaoDoanhThuGiaoVien",
                columns: new[] { "MaHoSoGiaoVien", "Thang", "Nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoViPham_AdminXuLy",
                table: "BaoCaoViPham",
                column: "AdminXuLy");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoViPham_MaNguoiDungBaoCao_LoaiDoiTuong_MaDoiTuong",
                table: "BaoCaoViPham",
                columns: new[] { "MaNguoiDungBaoCao", "LoaiDoiTuong", "MaDoiTuong" });

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoViPham_TrangThai_NgayTao",
                table: "BaoCaoViPham",
                columns: new[] { "TrangThai", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_BinhLuan_MaBaiDang_DaXoaAn",
                table: "BinhLuan",
                columns: new[] { "MaBaiDang", "DaXoaAn" });

            migrationBuilder.CreateIndex(
                name: "IX_BinhLuan_MaNguoiDung",
                table: "BinhLuan",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_BoDe_MaMonHoc",
                table: "BoDe",
                column: "MaMonHoc");

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhHeThong_Khoa",
                table: "CauHinhHeThong",
                column: "Khoa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChinhSachHuy_TrangThai_HieuLucTu",
                table: "ChinhSachHuy",
                columns: new[] { "TrangThai", "HieuLucTu" });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietBaiLam_MaBaiLam_MaCauHoi",
                table: "ChiTietBaiLam",
                columns: new[] { "MaBaiLam", "MaCauHoi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietBaiLam_MaCauHoi",
                table: "ChiTietBaiLam",
                column: "MaCauHoi");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietBaiLam_MaDapAnChon",
                table: "ChiTietBaiLam",
                column: "MaDapAnChon");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietDe_MaBoDe_MaCauHoi",
                table: "ChiTietDe",
                columns: new[] { "MaBoDe", "MaCauHoi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietDe_MaBoDe_ThuTu",
                table: "ChiTietDe",
                columns: new[] { "MaBoDe", "ThuTu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietDe_MaCauHoi",
                table: "ChiTietDe",
                column: "MaCauHoi");

            migrationBuilder.CreateIndex(
                name: "IX_ChuongHoc_MaKhoaHoc_ThuTu",
                table: "ChuongHoc",
                columns: new[] { "MaKhoaHoc", "ThuTu" });

            migrationBuilder.CreateIndex(
                name: "IX_DangKyKhoaHoc_MaHoSoHocSinh_MaKhoaHoc",
                table: "DangKyKhoaHoc",
                columns: new[] { "MaHoSoHocSinh", "MaKhoaHoc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DangKyKhoaHoc_MaKhoaHoc",
                table: "DangKyKhoaHoc",
                column: "MaKhoaHoc");

            migrationBuilder.CreateIndex(
                name: "IX_DanhGia_MaDatLich",
                table: "DanhGia",
                column: "MaDatLich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DapAn_MaCauHoi",
                table: "DapAn",
                column: "MaCauHoi");

            migrationBuilder.CreateIndex(
                name: "IX_DatLich_MaChinhSachHuy",
                table: "DatLich",
                column: "MaChinhSachHuy");

            migrationBuilder.CreateIndex(
                name: "IX_DatLich_MaHoSoHocSinh_TrangThai",
                table: "DatLich",
                columns: new[] { "MaHoSoHocSinh", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_DatLich_MaLichRanh",
                table: "DatLich",
                column: "MaLichRanh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DatLich_NguoiHuy",
                table: "DatLich",
                column: "NguoiHuy");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichThanhToan_MaGiaoDichNgoai",
                table: "GiaoDichThanhToan",
                column: "MaGiaoDichNgoai",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichThanhToan_MaViTien_NgayTao",
                table: "GiaoDichThanhToan",
                columns: new[] { "MaViTien", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichVi_MaViTien_NgayTao",
                table: "GiaoDichVi",
                columns: new[] { "MaViTien", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_GiaoVien_MonHoc_MaMonHoc",
                table: "GiaoVien_MonHoc",
                column: "MaMonHoc");

            migrationBuilder.CreateIndex(
                name: "IX_HoanTien_MaGiaoDichVi",
                table: "HoanTien",
                column: "MaGiaoDichVi",
                unique: true,
                filter: "\"MaGiaoDichVi\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HoanTien_MaYeuCauHuy",
                table: "HoanTien",
                column: "MaYeuCauHuy",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HocSinh_ToHop_MaToHopMon",
                table: "HocSinh_ToHop",
                column: "MaToHopMon");

            migrationBuilder.CreateIndex(
                name: "UX_HocSinh_ToHop_ToHopChinh",
                table: "HocSinh_ToHop",
                column: "MaHoSoHocSinh",
                unique: true,
                filter: "\"LaToHopChinh\"");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoGiaoVien_MaNguoiDung",
                table: "HoSoGiaoVien",
                column: "MaNguoiDung",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HoSoGiaoVien_NguoiDuyet",
                table: "HoSoGiaoVien",
                column: "NguoiDuyet");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoHocSinh_MaCapDo",
                table: "HoSoHocSinh",
                column: "MaCapDo");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoHocSinh_MaGoiPremium",
                table: "HoSoHocSinh",
                column: "MaGoiPremium");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoHocSinh_MaKhoiLop",
                table: "HoSoHocSinh",
                column: "MaKhoiLop");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoHocSinh_MaNguoiDung",
                table: "HoSoHocSinh",
                column: "MaNguoiDung",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhoaHocTriThuc_MaKhoiLop",
                table: "KhoaHocTriThuc",
                column: "MaKhoiLop");

            migrationBuilder.CreateIndex(
                name: "IX_KhoaHocTriThuc_MaMonHoc_MaKhoiLop_DaPhatHanh",
                table: "KhoaHocTriThuc",
                columns: new[] { "MaMonHoc", "MaKhoiLop", "DaPhatHanh" });

            migrationBuilder.CreateIndex(
                name: "IX_KhoaHocYeuThich_MaKhoaHoc",
                table: "KhoaHocYeuThich",
                column: "MaKhoaHoc");

            migrationBuilder.CreateIndex(
                name: "IX_KhoanTamGiu_MaDatLich",
                table: "KhoanTamGiu",
                column: "MaDatLich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LenhRutTien_AdminXuLy",
                table: "LenhRutTien",
                column: "AdminXuLy");

            migrationBuilder.CreateIndex(
                name: "IX_LenhRutTien_MaHoSoGiaoVien_TrangThai",
                table: "LenhRutTien",
                columns: new[] { "MaHoSoGiaoVien", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_LenhRutTien_MaTaiKhoanNhanTien",
                table: "LenhRutTien",
                column: "MaTaiKhoanNhanTien");

            migrationBuilder.CreateIndex(
                name: "IX_LichRanhGiaoVien_MaHoSoGiaoVien_ThoiGianBatDau_TrangThai",
                table: "LichRanhGiaoVien",
                columns: new[] { "MaHoSoGiaoVien", "ThoiGianBatDau", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_LichRanhGiaoVien_MaMonHoc",
                table: "LichRanhGiaoVien",
                column: "MaMonHoc");

            migrationBuilder.CreateIndex(
                name: "IX_MissionContribution_StudentId",
                table: "MissionContribution",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_MonHoc_MaKhoiLop",
                table: "MonHoc",
                column: "MaKhoiLop");

            migrationBuilder.CreateIndex(
                name: "IX_MonHoc_TrangThai",
                table: "MonHoc",
                column: "TrangThai");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_MaTaiKhoan",
                table: "NguoiDung",
                column: "MaTaiKhoan",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhiemVuNgay_MaMauNhiemVu",
                table: "NhiemVuNgay",
                column: "MaMauNhiemVu");

            migrationBuilder.CreateIndex(
                name: "IX_NopBaiTap_MaBaiLam",
                table: "NopBaiTap",
                column: "MaBaiLam");

            migrationBuilder.CreateIndex(
                name: "IX_NopBaiTap_MaBaiTapGiao_MaHoSoHocSinh",
                table: "NopBaiTap",
                columns: new[] { "MaBaiTapGiao", "MaHoSoHocSinh" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NopBaiTap_MaHoSoHocSinh",
                table: "NopBaiTap",
                column: "MaHoSoHocSinh");

            migrationBuilder.CreateIndex(
                name: "IX_PhanChiaDoanhThu_MaChinhSachHoaHong",
                table: "PhanChiaDoanhThu",
                column: "MaChinhSachHoaHong");

            migrationBuilder.CreateIndex(
                name: "IX_PhanChiaDoanhThu_MaKhoanTamGiu",
                table: "PhanChiaDoanhThu",
                column: "MaKhoanTamGiu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhienHoc1V1_MaDatLich",
                table: "PhienHoc1V1",
                column: "MaDatLich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhienHoc1V1_MaPhong",
                table: "PhienHoc1V1",
                column: "MaPhong");

            migrationBuilder.CreateIndex(
                name: "IX_QuotaAI_MaHoSoHocSinh_NgayReset",
                table: "QuotaAI",
                columns: new[] { "MaHoSoHocSinh", "NgayReset" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_Email",
                table: "TaiKhoan",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_TenDangNhap",
                table: "TaiKhoan",
                column: "TenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_VaiTro_MaVaiTro",
                table: "TaiKhoan_VaiTro",
                column: "MaVaiTro");

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoanNhanTien_MaHoSoGiaoVien",
                table: "TaiKhoanNhanTien",
                column: "MaHoSoGiaoVien");

            migrationBuilder.CreateIndex(
                name: "IX_TheoDoi_MaHoSoGiaoVien",
                table: "TheoDoi",
                column: "MaHoSoGiaoVien");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_MaNguoiDung",
                table: "ThongBao",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_TienDoBaiHoc_MaBaiHoc",
                table: "TienDoBaiHoc",
                column: "MaBaiHoc");

            migrationBuilder.CreateIndex(
                name: "IX_TienDoBaiHoc_MaHoSoHocSinh_MaBaiHoc",
                table: "TienDoBaiHoc",
                columns: new[] { "MaHoSoHocSinh", "MaBaiHoc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TienDoNhiemVu_MaHoSoHocSinh",
                table: "TienDoNhiemVu",
                column: "MaHoSoHocSinh");

            migrationBuilder.CreateIndex(
                name: "IX_TienDoNhiemVu_MaNhiemVuNgay_MaHoSoHocSinh",
                table: "TienDoNhiemVu",
                columns: new[] { "MaNhiemVuNgay", "MaHoSoHocSinh" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ToHop_MonHoc_MaMonHoc",
                table: "ToHop_MonHoc",
                column: "MaMonHoc");

            migrationBuilder.CreateIndex(
                name: "IX_ToHopMon_Loai_TrangThai",
                table: "ToHopMon",
                columns: new[] { "Loai", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_ToHopMon_MaNguoiTao",
                table: "ToHopMon",
                column: "MaNguoiTao");

            migrationBuilder.CreateIndex(
                name: "IX_VaiTro_TenVaiTro",
                table: "VaiTro",
                column: "TenVaiTro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ViTien_MaNguoiDung",
                table: "ViTien",
                column: "MaNguoiDung",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vote_MaNguoiDung",
                table: "Vote",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHuyBuoi_MaDatLich",
                table: "YeuCauHuyBuoi",
                column: "MaDatLich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHuyBuoi_MaNguoiDungHuy",
                table: "YeuCauHuyBuoi",
                column: "MaNguoiDungHuy");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHuyBuoi_NguoiDuyet",
                table: "YeuCauHuyBuoi",
                column: "NguoiDuyet");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHuyBuoi_TrangThai",
                table: "YeuCauHuyBuoi",
                column: "TrangThai");

            // The public API uses eight-byte optimistic concurrency tokens on both SQL providers.
            migrationBuilder.Sql("""
                CREATE SEQUENCE donet_rowversion_seq;
                CREATE FUNCTION donet_set_rowversion() RETURNS trigger LANGUAGE plpgsql AS $body$
                BEGIN
                    NEW."RowVersion" := int8send(nextval('donet_rowversion_seq'));
                    RETURN NEW;
                END;
                $body$;
                """);
            foreach (var table in new[] { "HoSoGiaoVien", "HoSoHocSinh", "ViTien", "LichRanhGiaoVien", "QuotaAI", "DatLich", "LenhRutTien", "KhoanTamGiu" })
            {
                migrationBuilder.Sql($"CREATE TRIGGER donet_rowversion BEFORE INSERT OR UPDATE ON \"{table}\" FOR EACH ROW EXECUTE FUNCTION donet_set_rowversion();");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AssignmentRecipient");

            migrationBuilder.DropTable(
                name: "BaoCaoDoanhThuAdmin");

            migrationBuilder.DropTable(
                name: "BaoCaoDoanhThuGiaoVien");

            migrationBuilder.DropTable(
                name: "BaoCaoViPham");

            migrationBuilder.DropTable(
                name: "BinhLuan");

            migrationBuilder.DropTable(
                name: "CauHinhHeThong");

            migrationBuilder.DropTable(
                name: "ChiTietBaiLam");

            migrationBuilder.DropTable(
                name: "ChiTietDe");

            migrationBuilder.DropTable(
                name: "DangKyKhoaHoc");

            migrationBuilder.DropTable(
                name: "DanhGia");

            migrationBuilder.DropTable(
                name: "GiaoDichThanhToan");

            migrationBuilder.DropTable(
                name: "GiaoVien_MonHoc");

            migrationBuilder.DropTable(
                name: "HoanTien");

            migrationBuilder.DropTable(
                name: "HocSinh_ToHop");

            migrationBuilder.DropTable(
                name: "KhoaHocYeuThich");

            migrationBuilder.DropTable(
                name: "LenhRutTien");

            migrationBuilder.DropTable(
                name: "MissionContribution");

            migrationBuilder.DropTable(
                name: "NopBaiTap");

            migrationBuilder.DropTable(
                name: "PhanChiaDoanhThu");

            migrationBuilder.DropTable(
                name: "PhienHoc1V1");

            migrationBuilder.DropTable(
                name: "QuotaAI");

            migrationBuilder.DropTable(
                name: "TaiKhoan_VaiTro");

            migrationBuilder.DropTable(
                name: "TheoDoi");

            migrationBuilder.DropTable(
                name: "ThongBao");

            migrationBuilder.DropTable(
                name: "TienDoBaiHoc");

            migrationBuilder.DropTable(
                name: "TienDoNhiemVu");

            migrationBuilder.DropTable(
                name: "ToHop_MonHoc");

            migrationBuilder.DropTable(
                name: "Vote");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "DapAn");

            migrationBuilder.DropTable(
                name: "GiaoDichVi");

            migrationBuilder.DropTable(
                name: "YeuCauHuyBuoi");

            migrationBuilder.DropTable(
                name: "TaiKhoanNhanTien");

            migrationBuilder.DropTable(
                name: "BaiLam");

            migrationBuilder.DropTable(
                name: "BaiTapGiao");

            migrationBuilder.DropTable(
                name: "ChinhSachHoaHong");

            migrationBuilder.DropTable(
                name: "KhoanTamGiu");

            migrationBuilder.DropTable(
                name: "VaiTro");

            migrationBuilder.DropTable(
                name: "BaiHoc");

            migrationBuilder.DropTable(
                name: "NhiemVuNgay");

            migrationBuilder.DropTable(
                name: "ToHopMon");

            migrationBuilder.DropTable(
                name: "BaiDang");

            migrationBuilder.DropTable(
                name: "CauHoi");

            migrationBuilder.DropTable(
                name: "ViTien");

            migrationBuilder.DropTable(
                name: "BoDe");

            migrationBuilder.DropTable(
                name: "DatLich");

            migrationBuilder.DropTable(
                name: "ChuongHoc");

            migrationBuilder.DropTable(
                name: "MauNhiemVu");

            migrationBuilder.DropTable(
                name: "ChinhSachHuy");

            migrationBuilder.DropTable(
                name: "HoSoHocSinh");

            migrationBuilder.DropTable(
                name: "LichRanhGiaoVien");

            migrationBuilder.DropTable(
                name: "KhoaHocTriThuc");

            migrationBuilder.DropTable(
                name: "CapDo");

            migrationBuilder.DropTable(
                name: "GoiPremium");

            migrationBuilder.DropTable(
                name: "HoSoGiaoVien");

            migrationBuilder.DropTable(
                name: "MonHoc");

            migrationBuilder.DropTable(
                name: "NguoiDung");

            migrationBuilder.DropTable(
                name: "KhoiLop");

            migrationBuilder.DropTable(
                name: "TaiKhoan");

            migrationBuilder.Sql("DROP FUNCTION donet_set_rowversion(); DROP SEQUENCE donet_rowversion_seq;");
        }
    }
}
