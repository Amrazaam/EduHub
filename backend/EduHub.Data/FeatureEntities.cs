namespace EduHub.Data;

// Small independent entities for the additional learning features.
public class Coupon
{
    public string Code { get; set; } = "";
    public int Percent { get; set; }
    public bool Active { get; set; } = true;
}

public class LessonNote
{
    public string StudentId { get; set; } = "";
    public int LessonId { get; set; }
    public string Text { get; set; } = "";
    public bool Bookmarked { get; set; }
}

public class CoursePost
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;
    public string Kind { get; set; } = "Question";
    public int? ParentId { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReviewVote
{
    public int ReviewId { get; set; }
    public string StudentId { get; set; } = "";
}

public class LearningNotification
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
