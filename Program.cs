// C# Library Management System
// Edition: Demo Suite
// Run: dotnet run   OR   csc Program.cs && Program.exe

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// ── Models ──────────────────────────────────────────────────

class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string ISBN { get; set; } = "";
    public string Genre { get; set; } = "";
    public int Year { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int BorrowedBy { get; set; } = 0;  // Member ID
    public DateTime? DueDate { get; set; }

    public override string ToString() =>
        $"[{Id}] \"{Title}\" by {Author} | ISBN:{ISBN} | {Genre} ({Year}) | {(IsAvailable ? "✅ Available" : $"❌ Borrowed (Due: {DueDate:yyyy-MM-dd})")}";
}

class Member
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime JoinDate { get; set; } = DateTime.Now;
    public List<int> BorrowedBookIds { get; set; } = new();

    public override string ToString() =>
        $"[{Id}] {Name} | {Email} | {Phone} | Books: {BorrowedBookIds.Count}";
}

// ── Library System ───────────────────────────────────────────

class Library
{
    private List<Book> books = new();
    private List<Member> members = new();
    private int nextBookId = 1;
    private int nextMemberId = 1;
    private const string BooksFile = "books.json";
    private const string MembersFile = "members.json";
    private const int LoanDays = 14;
    private const double FinePerDay = 10.0; // LKR per day

    public Library() { Load(); }

    // ── BOOK OPERATIONS ─────────────────────────────────────

    public void AddBook()
    {
        Console.WriteLine("\n-- Add New Book --");
        Console.Write("Title  : "); var title = Console.ReadLine() ?? "";
        Console.Write("Author : "); var author = Console.ReadLine() ?? "";
        Console.Write("ISBN   : "); var isbn = Console.ReadLine() ?? "";
        Console.Write("Genre  : "); var genre = Console.ReadLine() ?? "";
        Console.Write("Year   : ");
        int.TryParse(Console.ReadLine(), out int year);

        if (string.IsNullOrWhiteSpace(title)) { Console.WriteLine("❌ Title required."); return; }
        var book = new Book { Id = nextBookId++, Title = title, Author = author, ISBN = isbn, Genre = genre, Year = year };
        books.Add(book);
        Save();
        Console.WriteLine($"✅ Book added! ID: {book.Id}");
    }

    public void ListBooks()
    {
        if (!books.Any()) { Console.WriteLine("📚 No books in library."); return; }
        Console.WriteLine($"\n── Books ({books.Count}) ──");
        foreach (var b in books.OrderBy(b => b.Id)) Console.WriteLine("  " + b);
    }

    public void SearchBooks()
    {
        Console.Write("\nSearch (title/author/ISBN/genre): ");
        var q = (Console.ReadLine() ?? "").ToLower();
        var results = books.Where(b =>
            b.Title.ToLower().Contains(q) ||
            b.Author.ToLower().Contains(q) ||
            b.ISBN.Contains(q) ||
            b.Genre.ToLower().Contains(q)).ToList();
        if (!results.Any()) Console.WriteLine("❌ No books found.");
        else results.ForEach(b => Console.WriteLine("  " + b));
    }

    public void DeleteBook()
    {
        Console.Write("\nBook ID to delete: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) { Console.WriteLine("❌ Invalid."); return; }
        var book = books.FirstOrDefault(b => b.Id == id);
        if (book == null) { Console.WriteLine("❌ Book not found."); return; }
        if (!book.IsAvailable) { Console.WriteLine("❌ Cannot delete — currently borrowed."); return; }
        books.Remove(book);
        Save();
        Console.WriteLine($"🗑️ Deleted: {book.Title}");
    }

    // ── MEMBER OPERATIONS ────────────────────────────────────

    public void AddMember()
    {
        Console.WriteLine("\n-- Register New Member --");
        Console.Write("Name  : "); var name = Console.ReadLine() ?? "";
        Console.Write("Email : "); var email = Console.ReadLine() ?? "";
        Console.Write("Phone : "); var phone = Console.ReadLine() ?? "";
        if (string.IsNullOrWhiteSpace(name)) { Console.WriteLine("❌ Name required."); return; }
        var m = new Member { Id = nextMemberId++, Name = name, Email = email, Phone = phone };
        members.Add(m);
        Save();
        Console.WriteLine($"✅ Member registered! ID: {m.Id}");
    }

    public void ListMembers()
    {
        if (!members.Any()) { Console.WriteLine("👥 No members."); return; }
        Console.WriteLine($"\n── Members ({members.Count}) ──");
        foreach (var m in members.OrderBy(m => m.Id)) Console.WriteLine("  " + m);
    }

    // ── BORROW / RETURN ──────────────────────────────────────

    public void IssueBook()
    {
        Console.Write("\nMember ID: ");
        if (!int.TryParse(Console.ReadLine(), out int mid)) { Console.WriteLine("❌ Invalid."); return; }
        var member = members.FirstOrDefault(m => m.Id == mid);
        if (member == null) { Console.WriteLine("❌ Member not found."); return; }

        if (member.BorrowedBookIds.Count >= 3) { Console.WriteLine("❌ Member already has 3 books (limit reached)."); return; }

        Console.Write("Book ID: ");
        if (!int.TryParse(Console.ReadLine(), out int bid)) { Console.WriteLine("❌ Invalid."); return; }
        var book = books.FirstOrDefault(b => b.Id == bid);
        if (book == null) { Console.WriteLine("❌ Book not found."); return; }
        if (!book.IsAvailable) { Console.WriteLine("❌ Book not available."); return; }

        book.IsAvailable = false;
        book.BorrowedBy = mid;
        book.DueDate = DateTime.Now.AddDays(LoanDays);
        member.BorrowedBookIds.Add(bid);
        Save();

        Console.WriteLine($"✅ Issued: \"{book.Title}\" to {member.Name}");
        Console.WriteLine($"   Due Date: {book.DueDate:yyyy-MM-dd}");
    }

    public void ReturnBook()
    {
        Console.Write("\nBook ID to return: ");
        if (!int.TryParse(Console.ReadLine(), out int bid)) { Console.WriteLine("❌ Invalid."); return; }
        var book = books.FirstOrDefault(b => b.Id == bid);
        if (book == null) { Console.WriteLine("❌ Book not found."); return; }
        if (book.IsAvailable) { Console.WriteLine("❌ Book is not borrowed."); return; }

        var member = members.FirstOrDefault(m => m.Id == book.BorrowedBy);
        double fine = 0;
        if (book.DueDate.HasValue && DateTime.Now > book.DueDate.Value) {
            int overdueDays = (int)(DateTime.Now - book.DueDate.Value).TotalDays;
            fine = overdueDays * FinePerDay;
            Console.WriteLine($"⚠️  Overdue by {overdueDays} day(s). Fine: LKR {fine:F2}");
        }

        book.IsAvailable = true;
        book.BorrowedBy = 0;
        book.DueDate = null;
        member?.BorrowedBookIds.Remove(bid);
        Save();

        Console.WriteLine($"✅ Returned: \"{book.Title}\"{(fine > 0 ? $" | Fine collected: LKR {fine:F2}" : "")}");
    }

    public void ShowOverdue()
    {
        var overdue = books.Where(b => !b.IsAvailable && b.DueDate.HasValue && DateTime.Now > b.DueDate.Value).ToList();
        Console.WriteLine($"\n── Overdue Books ({overdue.Count}) ──");
        if (!overdue.Any()) { Console.WriteLine("✅ No overdue books!"); return; }
        foreach (var b in overdue) {
            int days = (int)(DateTime.Now - b.DueDate!.Value).TotalDays;
            var mem = members.FirstOrDefault(m => m.Id == b.BorrowedBy);
            Console.WriteLine($"  📕 \"{b.Title}\" | Overdue: {days}d | Fine: LKR {days * FinePerDay:F2} | Borrower: {mem?.Name ?? "Unknown"}");
        }
    }

    public void Statistics()
    {
        Console.WriteLine("\n── Library Statistics ──");
        Console.WriteLine($"  Total Books     : {books.Count}");
        Console.WriteLine($"  Available       : {books.Count(b => b.IsAvailable)}");
        Console.WriteLine($"  Borrowed        : {books.Count(b => !b.IsAvailable)}");
        Console.WriteLine($"  Total Members   : {members.Count}");
        Console.WriteLine($"  Overdue Books   : {books.Count(b => !b.IsAvailable && b.DueDate < DateTime.Now)}");
        var genres = books.GroupBy(b => b.Genre).OrderByDescending(g => g.Count());
        Console.WriteLine("  Top Genres:");
        foreach (var g in genres.Take(5)) Console.WriteLine($"    • {g.Key}: {g.Count()}");
    }

    // ── PERSISTENCE ──────────────────────────────────────────

    void Save()
    {
        var opts = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(BooksFile, JsonSerializer.Serialize(books, opts));
        File.WriteAllText(MembersFile, JsonSerializer.Serialize(members, opts));
    }

    void Load()
    {
        try
        {
            if (File.Exists(BooksFile)) {
                books = JsonSerializer.Deserialize<List<Book>>(File.ReadAllText(BooksFile)) ?? new();
                nextBookId = books.Any() ? books.Max(b => b.Id) + 1 : 1;
            }
            if (File.Exists(MembersFile)) {
                members = JsonSerializer.Deserialize<List<Member>>(File.ReadAllText(MembersFile)) ?? new();
                nextMemberId = members.Any() ? members.Max(m => m.Id) + 1 : 1;
            }
            Console.WriteLine($"📚 Loaded {books.Count} books, {members.Count} members.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Could not parse saved library data ({ex.Message}). Starting fresh.");
            books = new();
            members = new();
        }
    }
}

// ── Main Program ─────────────────────────────────────────────

class Program
{
    static Library lib = new Library();

    static void Main()
    {
        Console.WriteLine("╔═══════════════════════════════════╗");
        Console.WriteLine("║   LIBRARY MANAGEMENT SYSTEM v1.0 ║");
        Console.WriteLine("║   Edition: Demo Suite             ║");
        Console.WriteLine("║   Language: C#                    ║");
        Console.WriteLine("╚═══════════════════════════════════╝");

        bool running = true;
        while (running) {
            Console.WriteLine("\n═══════════════════════");
            Console.WriteLine("  MAIN MENU");
            Console.WriteLine("═══════════════════════");
            Console.WriteLine("  Books:");
            Console.WriteLine("   1. Add Book");
            Console.WriteLine("   2. List All Books");
            Console.WriteLine("   3. Search Books");
            Console.WriteLine("   4. Delete Book");
            Console.WriteLine("  Members:");
            Console.WriteLine("   5. Register Member");
            Console.WriteLine("   6. List Members");
            Console.WriteLine("  Transactions:");
            Console.WriteLine("   7. Issue Book");
            Console.WriteLine("   8. Return Book");
            Console.WriteLine("   9. Overdue Report");
            Console.WriteLine("   10. Statistics");
            Console.WriteLine("   0. Exit");
            Console.Write("Choose: ");

            switch (Console.ReadLine()?.Trim()) {
                case "1": lib.AddBook(); break;
                case "2": lib.ListBooks(); break;
                case "3": lib.SearchBooks(); break;
                case "4": lib.DeleteBook(); break;
                case "5": lib.AddMember(); break;
                case "6": lib.ListMembers(); break;
                case "7": lib.IssueBook(); break;
                case "8": lib.ReturnBook(); break;
                case "9": lib.ShowOverdue(); break;
                case "10": lib.Statistics(); break;
                case "0": running = false; Console.WriteLine("Goodbye!"); break;
                default: Console.WriteLine("Invalid option."); break;
            }
        }
    }
}
