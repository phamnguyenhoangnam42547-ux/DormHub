
import { useEffect, useState } from "react";
import {
  LayoutDashboard, Building2, Users, FileText, Receipt,
  DoorOpen, LogOut, Menu, X, RefreshCw, Search,
  BedDouble, UserRound, FileCheck, Wallet
} from "lucide-react";

import {
  login,
  logout,
  getRooms,
  getStudents,
  getContracts,
  getContract,
  getInvoices,
  createContract,
  renewContract,
  terminateContract,
  type LoginResponse,
  type Room,
  type Student,
  type Contract,
  type Invoice,
  type CreateContractRequest,
  type RenewContractRequest
} from "./services/api";

import "./App.css";

type Page =
  | "overview"
  | "rooms"
  | "students"
  | "contracts"
  | "invoices"
  | "gate";

const menuItems = [
  { id: "overview", label: "Tổng quan", icon: LayoutDashboard },
  { id: "rooms", label: "Quản lý phòng", icon: Building2 },
  { id: "students", label: "Sinh viên", icon: Users },
  { id: "contracts", label: "Hợp đồng", icon: FileText },
  { id: "invoices", label: "Hóa đơn", icon: Receipt },
  { id: "gate", label: "Kiểm soát cổng", icon: DoorOpen },
] as const;

const money = (value: number) =>
  new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0,
  }).format(value);

const displayStatus = (status: string | number) =>
  String(status);

function App() {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [loadingLogin, setLoadingLogin] = useState(false);
  const [error, setError] = useState("");

  const [account, setAccount] = useState<LoginResponse | null>(() => {
    const token = localStorage.getItem("dormhub_token");
    const role = localStorage.getItem("dormhub_role");

    return token && role
      ? { accessToken: token, expiresAtUtc: "", role, studentId: null }
      : null;
  });

  const [page, setPage] = useState<Page>("overview");
  const [mobileMenu, setMobileMenu] = useState(false);

  const [rooms, setRooms] = useState<Room[]>([]);
  const [students, setStudents] = useState<Student[]>([]);
  const [contracts, setContracts] = useState<Contract[]>([]);
  const [selectedContract, setSelectedContract] = useState<Contract | null>(null);
  const [contractDetailLoading, setContractDetailLoading] = useState(false);
  const [contractActionError, setContractActionError] = useState("");
  const [invoices, setInvoices] = useState<Invoice[]>([]);

  const [loadingData, setLoadingData] = useState(false);
  const [dataError, setDataError] = useState("");
  const [search, setSearch] = useState("");

  const loadData = async () => {
    setLoadingData(true);
    setDataError("");

    const results = await Promise.allSettled([
      getRooms(),
      getStudents(),
      getContracts(),
      getInvoices(),
    ]);

    if (results[0].status === "fulfilled") {
      setRooms(results[0].value);
    }

    if (results[1].status === "fulfilled") {
      setStudents(results[1].value);
    }

    if (results[2].status === "fulfilled") {
      setContracts(results[2].value);
    }

    if (results[3].status === "fulfilled") {
      setInvoices(results[3].value);
    }

    if (results.every((item) => item.status === "rejected")) {
      setDataError(
        "Không thể tải dữ liệu. Vui lòng kiểm tra kết nối API và đăng nhập."
      );
    }

    setLoadingData(false);
  };

  useEffect(() => {
    if (account) {
      void loadData();
    }
  }, [account]);

  const handleLogin = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError("");

    if (!username.trim() || !password) {
      setError("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");
      return;
    }

    try {
      setLoadingLogin(true);
      const result = await login(username.trim(), password);
      setAccount(result);
      setPassword("");
    } catch {
      setError("Đăng nhập thất bại. Vui lòng kiểm tra tài khoản, mật khẩu và kết nối API.");
    } finally {
      setLoadingLogin(false);
    }
  };

  const handleLogout = () => {
    logout();
    setAccount(null);
    setPage("overview");
    setUsername("");
    setPassword("");
    setError("");
  };
  const handleViewContract = async (id: string) => {
  setContractDetailLoading(true);
  setContractActionError("");

  try {
    const contract = await getContract(id);
    setSelectedContract(contract);
  } catch {
    setContractActionError("Không thể tải thông tin hợp đồng.");
  } finally {
    setContractDetailLoading(false);
  }
};

  const filteredStudents = students.filter((student) =>
    `${student.studentCode} ${student.fullName} ${student.email ?? ""}`
      .toLowerCase()
      .includes(search.toLowerCase())
  );

  if (!account) {
    return (
      <div className="login-page">
        <section className="login-intro">
          <div className="login-brand">
            <Building2 size={32} />
            <span>DormHub</span>
          </div>

          <div className="login-intro-content">
            <span className="eyebrow">SMART DORMITORY MANAGEMENT</span>
            <h1>Quản lý ký túc xá thông minh và dễ dàng.</h1>
            <p>
              Nền tảng tập trung quản lý sinh viên, phòng ở,
              hợp đồng và hóa đơn trong cùng một hệ thống.
            </p>
          </div>

          <p className="login-footer">© 2026 DormHub Management System</p>
        </section>

        <section className="login-panel">
          <form className="login-card" onSubmit={handleLogin}>
            <div className="login-card-icon">
              <Building2 size={30} />
            </div>

            <h2>Chào mừng trở lại!</h2>
            <p>Đăng nhập để tiếp tục sử dụng DormHub.</p>

            <label htmlFor="username">Tên đăng nhập</label>
            <input
              id="username"
              value={username}
              onChange={(event) => setUsername(event.target.value)}
              placeholder="Nhập tên đăng nhập"
              autoComplete="username"
            />

            <label htmlFor="password">Mật khẩu</label>
            <input
              id="password"
              type="password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              placeholder="Nhập mật khẩu"
              autoComplete="current-password"
            />

            {error && <div className="login-error">{error}</div>}

            <button className="login-submit" disabled={loadingLogin}>
              {loadingLogin ? "Đang đăng nhập..." : "Đăng nhập"}
            </button>

            <div className="login-note">
              Đăng nhập bảo mật bằng JWT
            </div>
          </form>
        </section>
      </div>
    );
  }

  const totalCapacity = rooms.reduce(
    (sum, room) => sum + room.capacity,
    0
  );

  const totalOccupied = rooms.reduce(
    (sum, room) => sum + room.occupied,
    0
  );

  const occupancy = totalCapacity > 0
    ? Math.round((totalOccupied / totalCapacity) * 100)
    : 0;

  const pageTitle =
    menuItems.find((item) => item.id === page)?.label ?? "Tổng quan";

  return (
    <div className="app-shell">
      {mobileMenu && (
        <button
          className="mobile-overlay"
          onClick={() => setMobileMenu(false)}
          aria-label="Đóng menu"
        />
      )}

      <aside className={`sidebar ${mobileMenu ? "sidebar-open" : ""}`}>
        <div className="sidebar-brand">
          <div className="sidebar-brand-icon">
            <Building2 size={25} />
          </div>
          <span>Dorm<span>Hub</span></span>
          <button
            className="mobile-close"
            onClick={() => setMobileMenu(false)}
            aria-label="Đóng menu"
          >
            <X size={20} />
          </button>
        </div>

        <div className="sidebar-label">MENU CHÍNH</div>

        <nav className="sidebar-nav">
          {menuItems.map((item) => {
            const Icon = item.icon;

            return (
              <button
                key={item.id}
                className={`nav-item ${page === item.id ? "nav-active" : ""}`}
                onClick={() => {
                  setPage(item.id);
                  setMobileMenu(false);
                  setSearch("");
                }}
              >
                <Icon size={19} />
                <span>{item.label}</span>
              </button>
            );
          })}
        </nav>

        <div className="sidebar-bottom">
          <div className="admin-profile">
            <div className="admin-avatar">A</div>
            <div>
              <strong>Administrator</strong>
              <span>{account.role}</span>
            </div>
          </div>

          <button className="sidebar-logout" onClick={handleLogout}>
            <LogOut size={18} />
            Đăng xuất
          </button>
        </div>
      </aside>

      <main className="main-area">
        <header className="main-header">
          <div className="header-left">
            <button
              className="mobile-menu-button"
              onClick={() => setMobileMenu(true)}
              aria-label="Mở menu"
            >
              <Menu size={23} />
            </button>
            <div>
              <h1>{pageTitle}</h1>
              <p>DORMHUB MANAGEMENT SYSTEM</p>
            </div>
          </div>

          <div className="header-actions">
            <button
              className="refresh-button"
              onClick={() => void loadData()}
              disabled={loadingData}
            >
              <RefreshCw size={17} className={loadingData ? "spinning" : ""} />
              Làm mới
            </button>
            <div className="header-avatar">A</div>
          </div>
        </header>

        <div className="page-content">
          {dataError && (
            <div className="data-error">{dataError}</div>
          )}

          {loadingData && (
            <div className="loading-line">Đang tải dữ liệu từ máy chủ...</div>
          )}

          {page === "overview" && (
            <>
              <div className="welcome-banner">
                <div>
                  <span>TRUNG TÂM ĐIỀU HÀNH</span>
                  <h2>Xin chào, Admin!</h2>
                  <p>Chào mừng bạn đến với hệ thống quản lý ký túc xá DormHub.</p>
                </div>
                <Building2 size={76} />
              </div>

              <div className="stats-grid">
                <StatCard
                  title="Tổng số phòng"
                  value={rooms.length}
                  note={`${totalOccupied}/${totalCapacity} chỗ đã sử dụng`}
                  icon={<BedDouble size={23} />}
                />
                <StatCard
                  title="Sinh viên"
                  value={students.length}
                  note="Tài khoản sinh viên"
                  icon={<UserRound size={23} />}
                />
                <StatCard
                  title="Hợp đồng"
                  value={contracts.length}
                  note="Tổng hợp đồng"
                  icon={<FileCheck size={23} />}
                />
                <StatCard
                  title="Hóa đơn"
                  value={invoices.length}
                  note="Tổng hóa đơn"
                  icon={<Wallet size={23} />}
                />
              </div>

              <div className="dashboard-grid">
                <section className="content-card occupancy-card">
                  <div className="card-heading">
                    <div>
                      <h3>Tình trạng sử dụng phòng</h3>
                      <p>Tổng quan sức chứa hiện tại</p>
                    </div>
                    <Building2 size={21} />
                  </div>

                  <div className="occupancy-number">{occupancy}%</div>
                  <div className="progress-track">
                    <div
                      className="progress-value"
                      style={{ width: `${occupancy}%` }}
                    />
                  </div>

                  <div className="occupancy-details">
                    <span>Đang sử dụng: <strong>{totalOccupied}</strong></span>
                    <span>Còn trống: <strong>{Math.max(0, totalCapacity - totalOccupied)}</strong></span>
                  </div>
                </section>

                <section className="content-card">
                  <div className="card-heading">
                    <div>
                      <h3>Tổng quan tài chính</h3>
                      <p>Tổng giá trị hóa đơn hiện có</p>
                    </div>
                    <Wallet size={21} />
                  </div>
                  <div className="finance-number">
                    {money(invoices.reduce((sum, invoice) => sum + invoice.totalAmount, 0))}
                  </div>
                  <p className="muted-text">
                    Dữ liệu được lấy từ API hóa đơn
                  </p>
                </section>
              </div>

              <section className="content-card table-card">
                <div className="card-heading">
                  <div>
                    <h3>Danh sách phòng</h3>
                    <p>Dữ liệu phòng từ hệ thống</p>
                  </div>
                  <button className="text-action" onClick={() => setPage("rooms")}>
                    Xem tất cả
                  </button>
                </div>
                <RoomTable rooms={rooms.slice(0, 5)} />
              </section>

              <section className="content-card table-card">
                <div className="card-heading">
                  <div>
                    <h3>Hóa đơn gần đây</h3>
                    <p>Danh sách hóa đơn mới nhất</p>
                  </div>
                  <button className="text-action" onClick={() => setPage("invoices")}>
                    Xem tất cả
                  </button>
                </div>
                <InvoiceTable invoices={invoices.slice(0, 5)} />
              </section>
            </>
          )}

          {page === "rooms" && (
            <section className="content-card table-card">
              <div className="card-heading">
                <div>
                  <h3>Quản lý phòng</h3>
                  <p>{rooms.length} phòng trong hệ thống</p>
                </div>
              </div>
              <RoomTable rooms={rooms} />
            </section>
          )}

          {page === "students" && (
            <section className="content-card table-card">
              <div className="card-heading">
                <div>
                  <h3>Quản lý sinh viên</h3>
                  <p>{students.length} sinh viên trong hệ thống</p>
                </div>
              </div>
              <div className="table-search">
                <Search size={18} />
                <input
                  value={search}
                  onChange={(event) => setSearch(event.target.value)}
                  placeholder="Tìm theo mã sinh viên, họ tên hoặc email..."
                />
              </div>
              <StudentTable students={filteredStudents} />
            </section>
          )}

          {page === "contracts" && (
            <section className="content-card table-card">
              <div className="card-heading">
                <div>
                  <h3>Quản lý hợp đồng</h3>
                  <p>{contracts.length} hợp đồng trong hệ thống</p>
                </div>
              </div>
                     <ContractTable
                contracts={contracts}
                onView={handleViewContract}
              />
              {contractDetailLoading && (
  <p className="loading-line">Đang tải chi tiết hợp đồng...</p>
)}

{contractActionError && (
  <p className="data-error">{contractActionError}</p>
)}

{selectedContract && (
  <div className="modal-overlay">
    <div className="contract-modal">
      <div className="card-heading">
        <div>
          <h3>Chi tiết hợp đồng</h3>
          <p>Thông tin hợp đồng</p>
        </div>
        <button
          type="button"
          onClick={() => setSelectedContract(null)}
        >
          Đóng
        </button>
      </div>

      <div className="contract-detail-grid">
        <div><strong>Sinh viên</strong><p>{selectedContract.studentName}</p></div>
        <div><strong>Mã sinh viên</strong><p>{selectedContract.studentCode}</p></div>
        <div><strong>Tòa nhà</strong><p>{selectedContract.building}</p></div>
        <div><strong>Phòng</strong><p>{selectedContract.roomNumber}</p></div>
        <div><strong>Ngày bắt đầu</strong><p>{selectedContract.startDate}</p></div>
        <div><strong>Ngày kết thúc</strong><p>{selectedContract.endDate}</p></div>
        <div><strong>Trạng thái</strong><p>{displayStatus(selectedContract.status)}</p></div>
        <div><strong>Ngày chấm dứt</strong><p>{selectedContract.terminatedOn || "Chưa chấm dứt"}</p></div>
      </div>
    </div>
  </div>
)}
            </section>
          )}

          {page === "invoices" && (
            <section className="content-card table-card">
              <div className="card-heading">
                <div>
                  <h3>Quản lý hóa đơn</h3>
                  <p>{invoices.length} hóa đơn trong hệ thống</p>
                </div>
              </div>
              <InvoiceTable invoices={invoices} />
            </section>
          )}

          {page === "gate" && (
            <section className="content-card empty-feature">
              <DoorOpen size={42} />
              <h3>Kiểm soát cổng ra vào</h3>
              <p>
                Backend đã hỗ trợ quét QR và xem nhật ký ra vào.
                Giao diện quét QR sẽ được triển khai ở bước tiếp theo.
              </p>
            </section>
          )}

          <footer className="page-footer">
            © 2026 DormHub · Dormitory Management System
          </footer>
        </div>
      </main>
    </div>
  );
}

function StatCard({
  title,
  value,
  note,
  icon,
}: {
  title: string;
  value: number;
  note: string;
  icon: React.ReactNode;
}) {
  return (
    <section className="stat-card">
      <div className="stat-top">
        <span>{title}</span>
        <div className="stat-icon">{icon}</div>
      </div>
      <strong>{value.toLocaleString("vi-VN")}</strong>
      <p>{note}</p>
    </section>
  );
}

function RoomTable({ rooms }: { rooms: Room[] }) {
  if (!rooms.length) return <EmptyTable />;

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Tòa nhà</th>
            <th>Phòng</th>
            <th>Sức chứa</th>
            <th>Đang ở</th>
            <th>Giá mỗi tháng</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          {rooms.map((room) => (
            <tr key={room.id}>
              <td>{room.building}</td>
              <td><strong>{room.number}</strong></td>
              <td>{room.capacity}</td>
              <td>{room.occupied}</td>
              <td>{money(room.monthlyPrice)}</td>
              <td><span className="status-pill">{displayStatus(room.status)}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function StudentTable({ students }: { students: Student[] }) {
  if (!students.length) return <EmptyTable />;

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Mã sinh viên</th>
            <th>Họ và tên</th>
            <th>Email</th>
            <th>Số điện thoại</th>
          </tr>
        </thead>
        <tbody>
          {students.map((student) => (
            <tr key={student.id}>
              <td><strong>{student.studentCode}</strong></td>
              <td>{student.fullName}</td>
              <td>{student.email || "—"}</td>
              <td>{student.phone || "—"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function ContractTable({
  contracts,
  onView
}: {
  contracts: Contract[];
  onView: (id: string) => void;
}) {
  if (!contracts.length) return <EmptyTable />;

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Sinh viên</th>
            <th>Mã sinh viên</th>
            <th>Tòa nhà</th>
            <th>Phòng</th>
            <th>Ngày bắt đầu</th>
            <th>Ngày kết thúc</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          {contracts.map((contract) => (
            <tr key={contract.id}>
              <td>{contract.studentName}</td>
              <td>{contract.studentCode}</td>
              <td>{contract.building}</td>
              <td>{contract.roomNumber}</td>
              <td>{contract.startDate}</td>
              <td>{contract.endDate}</td>
              <td><span className="status-pill">{displayStatus(contract.status)}</span></td>
              <td>
  <button
    type="button"
    onClick={() => onView(contract.id)}
  >
    Xem chi tiết
  </button>
</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function InvoiceTable({ invoices }: { invoices: Invoice[] }) {
  if (!invoices.length) return <EmptyTable />;

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Sinh viên</th>
            <th>Phòng</th>
            <th>Kỳ hóa đơn</th>
            <th>Tiền phòng</th>
            <th>Tổng tiền</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          {invoices.map((invoice) => (
            <tr key={invoice.id}>
              <td>{invoice.studentName}</td>
              <td>{invoice.roomNumber}</td>
              <td>{invoice.month}/{invoice.year}</td>
              <td>{money(invoice.roomFee)}</td>
              <td><strong>{money(invoice.totalAmount)}</strong></td>
              <td><span className="status-pill">{displayStatus(invoice.status)}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function EmptyTable() {
  return (
    <div className="empty-table">
      Chưa có dữ liệu để hiển thị.
    </div>
  );
}

export default App;
