using AssignmentSystem.Api.Domain;

namespace AssignmentSystem.Api.Services;

/// <summary>
/// Single source of truth for "may this student write to this assignment right now".
/// Both the enforcement path (SubmissionService) and the display flag (StudentAssignmentDto.CanSubmit)
/// call these, so the UI can never advertise an action the API would reject.
/// </summary>
public static class SubmissionRules
{
    public static bool IsPastDeadline(Assignment assignment, DateTime utcNow) => utcNow > assignment.Deadline;

    /// <summary>Whether a first-time submission is currently allowed.</summary>
    public static bool CanCreate(Assignment assignment, DateTime utcNow, out string reason)
    {
        if (assignment.Status != AssignmentStatus.Published)
        {
            reason = "This assignment is not open for submissions.";
            return false;
        }

        if (IsPastDeadline(assignment, utcNow) && !assignment.AllowLateSubmission)
        {
            reason = "The deadline for this assignment has passed.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>Whether an existing submission may still be edited by its owner.</summary>
    public static bool CanUpdate(Assignment assignment, Submission submission, DateTime utcNow, out string reason)
    {
        // A teacher explicitly sending work back overrides the normal deadline lock.
        if (submission.Status == SubmissionStatus.ReturnedForResubmission)
        {
            reason = string.Empty;
            return true;
        }

        if (submission.Status == SubmissionStatus.Graded)
        {
            reason = "This submission has already been graded and can no longer be changed.";
            return false;
        }

        if (!assignment.AllowResubmission)
        {
            reason = "This assignment does not allow updating a submission.";
            return false;
        }

        if (assignment.Status != AssignmentStatus.Published)
        {
            reason = "This assignment is not open for submissions.";
            return false;
        }

        if (IsPastDeadline(assignment, utcNow))
        {
            reason = "The deadline has passed, so this submission can no longer be updated.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>Convenience for the student-facing DTO: can the student act on this assignment at all?</summary>
    public static bool CanSubmitNow(Assignment assignment, Submission? existing, DateTime utcNow) =>
        existing is null
            ? CanCreate(assignment, utcNow, out _)
            : CanUpdate(assignment, existing, utcNow, out _);

    /// <summary>Status a brand-new submission should carry.</summary>
    public static SubmissionStatus StatusForNewSubmission(Assignment assignment, DateTime utcNow) =>
        IsPastDeadline(assignment, utcNow) ? SubmissionStatus.Late : SubmissionStatus.Submitted;
}
