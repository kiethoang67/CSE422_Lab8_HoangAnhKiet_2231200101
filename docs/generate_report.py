import os
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH

os.makedirs("docs", exist_ok=True)


def get_font(size=14, bold=False):
    candidates = [
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
        "C:/Windows/Fonts/calibrib.ttf" if bold else "C:/Windows/Fonts/calibri.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def draw_box(draw, xy, title, lines, header_color="#1E3A5F", fill_color="#F8FAFC", border_color="#334155"):
    x1, y1, x2, y2 = xy
    draw.rectangle([x1, y1, x2, y2], fill=fill_color, outline=border_color, width=2)
    header_h = 30
    draw.rectangle([x1, y1, x2, y1 + header_h], fill=header_color, outline=border_color, width=2)
    f_title = get_font(13, bold=True)
    f_body = get_font(11, bold=False)
    draw.text((x1 + 8, y1 + 7), title, fill="white", font=f_title)
    cy = y1 + header_h + 6
    for line in lines:
        draw.text((x1 + 8, cy), line, fill="#0F172A", font=f_body)
        cy += 16


def draw_arrow(draw, p1, p2, label="", color="#334155"):
    draw.line([p1, p2], fill=color, width=2)
    # simple arrowhead
    import math
    angle = math.atan2(p2[1] - p1[1], p2[0] - p1[0])
    size = 9
    a1 = (p2[0] - size * math.cos(angle - math.pi / 6), p2[1] - size * math.sin(angle - math.pi / 6))
    a2 = (p2[0] - size * math.cos(angle + math.pi / 6), p2[1] - size * math.sin(angle + math.pi / 6))
    draw.polygon([p2, a1, a2], fill=color)
    if label:
        mx, my = (p1[0] + p2[0]) // 2, (p1[1] + p2[1]) // 2
        draw.text((mx + 4, my - 14), label, fill="#1E293B", font=get_font(11, bold=True))


def generate_uml_diagram(path):
    img = Image.new("RGB", (1300, 820), "white")
    draw = ImageDraw.Draw(img)
    draw.text((20, 14), "Part 2 - UML Class Diagram: Fitness Center Domain", fill="#0F172A", font=get_font(18, bold=True))

    # Interfaces
    draw_box(draw, (40, 60, 270, 145), "<<interface>> IEntity", ["+ Id : Guid"], header_color="#475569")
    draw_box(draw, (310, 60, 580, 160), "<<interface>> INotifiable", ["+ DisplayName : string", "+ Email : string", "+ PhoneNumber : string"], header_color="#475569")

    # Person
    draw_box(draw, (140, 210, 460, 355), "<<abstract>> Person", [
        "+ Id : Guid",
        "+ FullName : string",
        "+ Email : string",
        "+ PhoneNumber : string",
        "+ GetRoleSummary() : string"
    ], header_color="#0F4C81")

    draw_arrow(draw, (250, 210), (155, 145), "implements")
    draw_arrow(draw, (350, 210), (445, 160), "implements")

    # Member & Trainer
    draw_box(draw, (40, 420, 320, 610), "Member", [
        "+ MemberCode : string",
        "+ ActivePlan : MembershipPlan?",
        "+ MembershipStartDate : DateTime?",
        "+ MembershipEndDate : DateTime?",
        "+ AssignPlan(plan, start, end)",
        "+ IsMembershipActive(asOf) : bool"
    ], header_color="#1D4ED8")

    draw_box(draw, (350, 420, 600, 560), "Trainer", [
        "+ Specialty : string",
        "+ CertificationCode : string",
        "+ GetRoleSummary() : string"
    ], header_color="#1D4ED8")

    draw_arrow(draw, (180, 420), (260, 355), "extends")
    draw_arrow(draw, (475, 420), (350, 355), "extends")

    # MembershipPlan hierarchy
    draw_box(draw, (650, 60, 960, 210), "<<abstract>> MembershipPlan", [
        "+ Id : Guid",
        "+ Tier : MembershipTier",
        "+ Name : string",
        "+ MonthlyFee : decimal",
        "+ MaxClassesPerMonth : int?",
        "+ HasReachedClassLimit(count) : bool"
    ], header_color="#0F766E")

    draw_box(draw, (640, 260, 800, 340), "BasicPlan", ["500k VND, max 8"], header_color="#0D9488")
    draw_box(draw, (815, 260, 985, 340), "StandardPlan", ["800k VND, max 16"], header_color="#0D9488")
    draw_box(draw, (1000, 260, 1170, 340), "VipPlan", ["1.5M VND, unlim."], header_color="#0D9488")

    draw_arrow(draw, (720, 260), (760, 210), "")
    draw_arrow(draw, (900, 260), (850, 210), "")
    draw_arrow(draw, (1085, 260), (920, 210), "")
    draw_arrow(draw, (320, 480), (650, 150), "0..1 activePlan")

    # FitnessClass & ScheduleSlot
    draw_box(draw, (650, 400, 990, 600), "FitnessClass", [
        "+ Id : Guid",
        "+ Title : string",
        "+ TrainerId : Guid",
        "+ Schedule : ScheduleSlot",
        "+ Capacity : int",
        "+ IsCancelled : bool",
        "+ event ClassCancelled",
        "+ Cancel(reason) : void"
    ], header_color="#7C2D12")

    draw_box(draw, (1030, 410, 1270, 535), "<<record>> ScheduleSlot", [
        "+ StartTime : DateTime",
        "+ EndTime : DateTime",
        "+ OverlapsWith(other) : bool"
    ], header_color="#9333EA")

    draw_arrow(draw, (990, 470), (1030, 470), "has 1")
    draw_arrow(draw, (600, 480), (650, 480), "1 teaches 0..*")

    # Booking & Payment
    draw_box(draw, (140, 650, 490, 795), "Booking", [
        "+ Id : Guid",
        "+ MemberId : Guid",
        "+ ClassId : Guid",
        "+ Status : BookingStatus",
        "+ CountsTowardPlanLimit : bool",
        "+ MarkCancelledByClass() : void"
    ], header_color="#B45309")

    draw_box(draw, (650, 650, 990, 795), "Payment", [
        "+ Id : Guid",
        "+ MemberId : Guid",
        "+ Amount : decimal",
        "+ Status : PaymentStatus",
        "+ MarkCompleted() / MarkFailed()"
    ], header_color="#B45309")

    draw_arrow(draw, (240, 650), (200, 610), "0..*")
    draw_arrow(draw, (490, 690), (650, 550), "for 1")
    draw_arrow(draw, (650, 720), (320, 580), "0..* paid by")

    img.save(path)


def generate_microservices_diagram(path):
    img = Image.new("RGB", (1300, 820), "white")
    draw = ImageDraw.Draw(img)
    draw.text((20, 14), "Part 6 - Microservices Deployment Diagram (20 Branches, 50,000 Members)", fill="#0F172A", font=get_font(18, bold=True))

    # Clients
    draw_box(draw, (40, 70, 260, 150), "Mobile App (Members)", ["iOS / Android (Flutter)"], header_color="#1D4ED8")
    draw_box(draw, (40, 180, 260, 260), "Web App (Staff)", ["ASP.NET Core MVC"], header_color="#1D4ED8")

    # DMZ / Firewall / Load Balancer / API Gateway
    draw.rectangle([310, 55, 620, 285], outline="#DC2626", width=2)
    draw.text((320, 60), "DMZ / Edge Security Zone", fill="#DC2626", font=get_font(12, bold=True))
    draw_box(draw, (330, 85, 600, 155), "Firewall / WAF", ["TLS, Rate Limiting, DDoS"], header_color="#B91C1C")
    draw_box(draw, (330, 180, 600, 265), "Load Balancer + API Gateway", ["NGINX + YARP Gateway", "JWT Auth, Routing"], header_color="#0F4C81")

    draw_arrow(draw, (260, 110), (330, 115), "HTTPS")
    draw_arrow(draw, (260, 220), (330, 220), "HTTPS")

    # Service Registry
    draw_box(draw, (670, 70, 920, 160), "Service Registry", ["Consul / Eureka", "Health Checks & Discovery"], header_color="#6D28D9")
    draw_arrow(draw, (600, 200), (670, 120), "lookup")

    # Monitoring
    draw_box(draw, (970, 70, 1260, 175), "Monitoring & Observability", ["Prometheus + Grafana", "OpenTelemetry + ELK Logs"], header_color="#334155")

    # Microservices
    draw_box(draw, (60, 350, 330, 470), "Membership Service", [".NET 10 Web API", "Members, Plans, Quotas"], header_color="#0F766E")
    draw_box(draw, (365, 350, 650, 470), "Class & Booking Service", [".NET 10 Web API + Redis", "Peak 17:00-20:00 Scaling"], header_color="#0F766E")
    draw_box(draw, (685, 350, 955, 470), "Payment Service", [".NET 10 Worker/API", "Async Saga & Retries"], header_color="#0F766E")
    draw_box(draw, (990, 350, 1260, 470), "Notification Service", [".NET 10 Worker", "Email / SMS / Push"], header_color="#0F766E")

    draw_arrow(draw, (420, 265), (200, 350), "")
    draw_arrow(draw, (465, 265), (505, 350), "")
    draw_arrow(draw, (520, 265), (820, 350), "")

    # Message Queue
    draw_box(draw, (260, 530, 1060, 620), "Message Queue / Event Bus (RabbitMQ / Kafka)", [
        "Events: BookingConfirmed, PaymentRequested, PaymentFailed (DLQ + Retry), ClassCancelled"
    ], header_color="#B45309")

    draw_arrow(draw, (505, 470), (505, 530), "publish")
    draw_arrow(draw, (820, 530), (820, 470), "consume")
    draw_arrow(draw, (1120, 530), (1120, 470), "")
    draw_line_y = 575
    draw.line([(1060, draw_line_y), (1120, draw_line_y), (1120, 470)], fill="#334155", width=2)

    # Databases
    draw_box(draw, (60, 680, 330, 780), "Membership DB", ["PostgreSQL (Primary+Read)"], header_color="#1E293B")
    draw_box(draw, (365, 680, 650, 780), "Booking DB + Redis", ["PostgreSQL + Redis Cache"], header_color="#1E293B")
    draw_box(draw, (685, 680, 955, 780), "Payment DB", ["PostgreSQL (Ledger)"], header_color="#1E293B")
    draw_box(draw, (990, 680, 1260, 780), "Notification Log DB", ["MongoDB / PostgreSQL"], header_color="#1E293B")

    draw_arrow(draw, (195, 470), (195, 680), "")
    draw_arrow(draw, (505, 620), (505, 680), "")
    draw_arrow(draw, (820, 620), (820, 680), "")
    draw_arrow(draw, (1125, 470), (1125, 680), "")

    img.save(path)


def add_heading(doc, text, level=1):
    h = doc.add_heading(text, level=level)
    for r in h.runs:
        r.font.color.rgb = RGBColor(0x1E, 0x3A, 0x5F)
    return h


def add_code_block(doc, code):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.25)
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(6)
    r = p.add_run(code)
    r.font.name = "Consolas"
    r.font.size = Pt(9)
    r.font.color.rgb = RGBColor(0x1E, 0x29, 0x3B)


def build_docx(uml_path, ms_path, out_path):
    doc = Document()
    style = doc.styles["Normal"]
    style.font.name = "Calibri"
    style.font.size = Pt(11)

    # Header / Title
    title = doc.add_heading("EASTERN INTERNATIONAL UNIVERSITY\nSCHOOL OF COMPUTING AND INFORMATION TECHNOLOGY", level=0)
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER

    meta = doc.add_paragraph()
    meta.alignment = WD_ALIGN_PARAGRAPH.CENTER
    meta.add_run("Course Name: Coding Practice   |   Course Code: CSE 422\n").bold = True
    meta.add_run("LAB 8: FITNESS CENTER MANAGEMENT SYSTEM\n").bold = True
    meta.add_run("Student Full Name: Hoang Anh Kiet   |   Student ID: 2231200101\n")
    doc.add_paragraph()

    # PART 1
    add_heading(doc, "Part 1. Coding Style and Clean Code (10 marks)", level=1)
    add_heading(doc, "1.1 Problems Identified in Legacy member_mgr", level=2)
    problems = [
        "Poor Naming Conventions: 'member_mgr' violates C# PascalCase class naming; 'n', 'calc', 't', 'm', 'x' are cryptic single-letter or abbreviated identifiers.",
        "Magic Numbers: Plan types (1, 2, 3), monthly fees (500000, 800000, 1500000), and discount rates (0.05, 0.1, 0.15) are hardcoded without named constants or enums.",
        "Broken Encapsulation: 'public List<string> n' exposes mutable internal state directly, allowing external callers to clear or corrupt member data.",
        "Incorrect Data Type for Currency: 'double' is used for financial amounts, risking binary floating-point rounding inaccuracies instead of 'decimal'.",
        "Missing Input Validation & SRP Violation: No validation for negative/zero months or invalid plan types; the class mixes member list storage with fee calculation.",
        "Logic Error in Discount Calculation: Three sequential 'if' statements (m >= 3, m >= 6, m >= 12) execute cumulatively instead of being mutually exclusive. For 12 months, it applies 5%, then 10% on the remainder, then 15% on that remainder (~27.33% total discount instead of 15%)."
    ]
    for item in problems:
        doc.add_paragraph(item, style="List Bullet")

    add_heading(doc, "1.2 Refactored C# Implementation", level=2)
    doc.add_paragraph("Implemented in FitnessCenter.Domain/Legacy/MembershipFeeCalculator.cs using MembershipTier enum, decimal constants, read-only encapsulation, ArgumentOutOfRangeException guards, and mutually exclusive discount selection:")
    add_code_block(doc,
"""public decimal CalculateTotalFee(MembershipTier tier, int months)
{
    if (months <= 0)
        throw new ArgumentOutOfRangeException(nameof(months), "Duration must be at least 1 month.");

    decimal monthlyRate = tier switch
    {
        MembershipTier.Basic => BasicMonthlyFee,       // 500,000m
        MembershipTier.Standard => StandardMonthlyFee, // 800,000m
        MembershipTier.Vip => VipMonthlyFee,           // 1,500,000m
        _ => throw new ArgumentOutOfRangeException(nameof(tier))
    };

    decimal discountRate = GetDiscountRate(months); // >=12: 0.15m, >=6: 0.10m, >=3: 0.05m
    return (monthlyRate * months) * (1m - discountRate);
}""")

    # PART 2
    add_heading(doc, "Part 2. Object-Oriented Design (15 marks)", level=1)
    add_heading(doc, "2.1 UML Class Diagram", level=2)
    doc.add_picture(uml_path, width=Inches(6.5))

    add_heading(doc, "2.2 OOP Implementation, Events, and C# Record", level=2)
    doc.add_paragraph(
        "The FitnessCenter.Domain class library applies encapsulation with property validation (non-empty names, valid email/phone, positive capacity), "
        "abstraction and inheritance (abstract Person -> Member/Trainer; abstract MembershipPlan -> BasicPlan/StandardPlan/VipPlan), "
        "polymorphism (overridden HasReachedClassLimit and GetBenefitsSummary), and interfaces (IEntity, INotifiable)."
    )
    doc.add_paragraph(
        "Domain Event: FitnessClass raises 'public event EventHandler<ClassCancelledEventArgs>? ClassCancelled' when Cancel(reason) is called."
    )
    doc.add_paragraph(
        "Use of C# Record: 'ScheduleSlot(DateTime StartTime, DateTime EndTime)' and 'ClassCancelledEventArgs' are implemented as records. "
        "Records provide value-based equality (two slots with identical start/end times are equal), immutability by default (preventing accidental mutation of scheduled class times), and concise syntax."
    )

    # PART 3
    add_heading(doc, "Part 3. SOLID and Design Patterns (25 marks)", level=1)
    patterns = [
        ("Strategy Pattern (6 marks)", "IPricingStrategy with DurationDiscountPricingStrategy and HolidayPromoPricingStrategy injected into PricingService. New promotions or plan pricing rules can be added as new classes without modifying existing code."),
        ("Factory Method Pattern (5 marks)", "Abstract MembershipPlanFactory with BasicPlanFactory, StandardPlanFactory, and VipPlanFactory, resolved via PlanFactoryResolver based on MembershipTier."),
        ("Observer Pattern (6 marks)", "IClassNotificationObserver implemented by EmailNotificationObserver, SmsNotificationObserver, and PushNotificationObserver. ClassNotificationPublisher notifies all channels when FitnessClass raises ClassCancelled or ClassChanged."),
        ("Singleton Pattern via DI (3 marks)", "IFitnessLogger / CenterLogger registered via services.AddSingleton<IFitnessLogger, CenterLogger>() so all services and controllers share one thread-safe logger instance.")
    ]
    for title_p, desc_p in patterns:
        p = doc.add_paragraph()
        p.add_run(title_p + ": ").bold = True
        p.add_run(desc_p)

    add_heading(doc, "3.1 Five SOLID Principles in the Codebase (5 marks)", level=2)
    solids = [
        ("Single Responsibility (SRP): ", "MemberService manages member lifecycle, BookingService enforces booking rules, and MembershipFeeCalculator handles fee math."),
        ("Open/Closed (OCP): ", "IPricingStrategy and IClassNotificationObserver allow adding new discount strategies or notification channels (e.g., Zalo) without modifying PricingService or ClassNotificationPublisher."),
        ("Liskov Substitution (LSP): ", "BasicPlan, StandardPlan, and VipPlan are substitutable for MembershipPlan; Member and Trainer are substitutable for Person and INotifiable."),
        ("Interface Segregation (ISP): ", "Small, focused interfaces: IEntity (identity), INotifiable (contact details), IPricingStrategy (fee calculation), IClassNotificationObserver (notifications)."),
        ("Dependency Inversion (DIP): ", "Controllers and services depend on abstractions (IRepository<T>, IFitnessClassService, IBookingService, IFitnessLogger) rather than concrete implementations.")
    ]
    for s_title, s_desc in solids:
        p = doc.add_paragraph(style="List Bullet")
        p.add_run(s_title).bold = True
        p.add_run(s_desc)

    # PART 4
    add_heading(doc, "Part 4. Removing Duplication (10 marks)", level=1)
    doc.add_paragraph(
        "Generic Repository: IRepository<T> where T : class, IEntity and InMemoryRepository<T> eliminate repeated CRUD code across Member, FitnessClass, Trainer, Booking, and Payment."
    )
    doc.add_paragraph(
        "Caching Decorator: CachedFitnessClassService implements IFitnessClassService, wraps FitnessClassService, caches GetAll() and Filter() queries in IMemoryCache, and invalidates cache versions on Create, Update, Delete, or class cancellation without modifying FitnessClassService."
    )

    # PART 5
    add_heading(doc, "Part 5. ASP.NET Core MVC Web Application (20 marks)", level=1)
    doc.add_paragraph(
        "FitnessCenter.Web reuses all Domain and Application classes via DI (AddFitnessCenterApplication). "
        "It provides CRUD for Members (with search by name or code) and Fitness Classes (with filter by trainer or date), plus Book and Cancel Class workflows. "
        "Controllers remain thin (ModelState validation + delegating to services), while BookingService enforces all 4 rules: active membership, class capacity, monthly plan limit (exempting cancelled classes), and non-overlapping schedules."
    )

    # PART 6
    add_heading(doc, "Part 6. Software Architecture (20 marks)", level=1)
    add_heading(doc, "6.1 Quality Attributes Analysis (5 marks)", level=2)
    qas = [
        ("Scalability & Performance (Peak 17:00-20:00, 50,000 members): ", "Horizontal auto-scaling of stateless Class & Booking microservices behind a Load Balancer, paired with Redis caching for hot schedule queries."),
        ("Availability & Fault Tolerance (Payment failure must not block booking): ", "Asynchronous decoupling via RabbitMQ/Kafka. Booking succeeds immediately in PendingPayment state while Payment Service processes and retries asynchronously."),
        ("Data Consistency & Integrity (Prevent double-booking / overbooking): ", "Database-per-service isolation with optimistic concurrency / atomic seat counter in Booking DB and Saga compensation if a booking is later voided."),
        ("Security (20 branches, web & mobile clients): ", "Firewall/WAF in DMZ, TLS termination, and centralized JWT authentication at the API Gateway.")
    ]
    for q_t, q_d in qas:
        p = doc.add_paragraph(style="List Bullet")
        p.add_run(q_t).bold = True
        p.add_run(q_d)

    add_heading(doc, "6.2 .NET Solution Structure & Dependencies (3 marks)", level=2)
    doc.add_paragraph(
        "FitnessCenter.Domain (no dependencies) <- FitnessCenter.Application (depends on Domain) <- FitnessCenter.Web (depends on Application & Domain). "
        "FitnessCenter.Tests depends on Application & Domain to verify business rules independently of the UI."
    )

    add_heading(doc, "6.3 Microservices Deployment Diagram (8 marks)", level=2)
    doc.add_picture(ms_path, width=Inches(6.5))

    add_heading(doc, "6.4 Technology Stack & Class Booking Flow on Payment Failure (4 marks)", level=2)
    doc.add_paragraph(
        "Technologies: .NET 10 Web APIs, YARP API Gateway, NGINX Load Balancer, Consul Service Registry, PostgreSQL (per-service DBs), Redis (distributed cache), RabbitMQ (message queue), Prometheus + Grafana + OpenTelemetry (monitoring)."
    )
    doc.add_paragraph(
        "Booking Flow with Payment Failure: (1) Mobile/Web client sends POST /api/bookings through WAF -> Load Balancer -> API Gateway. "
        "(2) Booking Service validates membership, capacity, plan limit, and time overlap, saves the Booking, and decrements available spots. "
        "(3) Booking Service publishes BookingCreated/PaymentRequested to RabbitMQ and immediately returns 201 Created to the member. "
        "(4) Payment Service consumes the event; if payment fails, it logs the failure, retries via Dead-Letter/Retry Queue, and emits PaymentFailed so Notification Service asks the member to update payment—without cancelling or blocking the reserved class spot."
    )

    doc.save(out_path)


def export_pdf_via_word(docx_path, pdf_path):
    import win32com.client
    abs_docx = os.path.abspath(docx_path)
    abs_pdf = os.path.abspath(pdf_path)
    word = win32com.client.Dispatch("Word.Application")
    word.Visible = False
    try:
        doc = word.Documents.Open(abs_docx)
        doc.SaveAs(abs_pdf, FileFormat=17)  # 17 = wdFormatPDF
        doc.Close(False)
    finally:
        word.Quit()


if __name__ == "__main__":
    uml = "docs/uml_class_diagram.png"
    ms = "docs/microservices_deployment_diagram.png"
    out = "docs/Lab8_Report_HoangAnhKiet_2231200101.docx"
    pdf_out = "docs/Lab8_Report_HoangAnhKiet_2231200101.pdf"
    generate_uml_diagram(uml)
    generate_microservices_diagram(ms)
    build_docx(uml, ms, out)
    export_pdf_via_word(out, pdf_out)
    print(f"Generated {out} and {pdf_out}")
