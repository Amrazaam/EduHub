// Define extra learning, coupon and discussion records.
namespace EduHub.Data;
// Small independent entities for the additional learning features.
public class Coupon
{
    // Store the code value.
    public string Code { get; set; } = "";
    // Store the percent value.
    public int Percent { get; set; }
    // Store the active value.
    public bool Active { get; set; } = true;
}
// Define the lesson note type.
public class LessonNote
{
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
    // ID of the related lesson.
    public int LessonId { get; set; }
    // Store the text value.
    public string Text { get; set; } = "";
    // Whether the lesson is bookmarked.
    public bool Bookmarked { get; set; }
}
// Define the course post type.
public class CoursePost
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related course.
    public int CourseId { get; set; }
    // Store the author id value.
    public string AuthorId { get; set; } = "";
    // Store the author value.
    public ApplicationUser Author { get; set; } = null!;
    // Store the kind value.
    public string Kind { get; set; } = "Question";
    // Store the parent id value.
    public int? ParentId { get; set; }
    // Store the text value.
    public string Text { get; set; } = "";
    // Time when this record was created.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
// Define the review vote type.
public class ReviewVote
{
    // Store the review id value.
    public int ReviewId { get; set; }
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
}
// Define the learning notification type.
public class LearningNotification
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
    // Store the text value.
    public string Text { get; set; } = "";
    // Store the read value.
    public bool Read { get; set; }
    // Time when this record was created.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
