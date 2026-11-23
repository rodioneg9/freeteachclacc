using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Tests;

public class AssignmentFilterServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    private static AssignmentFilterEntry Entry(
        string id,
        string courseId = "course-1",
        string? topicId = null,
        string topicName = "Тема",
        DateTimeOffset? dueAt = null,
        DateTimeOffset? creationTime = null,
        SubmissionState? submission = null,
        string title = "Домашка") =>
        new(
            TestData.Assignment(
                id: id,
                courseId: courseId,
                title: title,
                dueAt: dueAt,
                topicId: topicId,
                creationTime: creationTime),
            submission,
            topicId is null ? null : topicName);

    // ---- combined filters --------------------------------------------------

    [Fact]
    public void CombinedTopicAndStatusFilterKeepsOnlyMatchingWorks()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("topic-submitted", topicId: "t1", submission: SubmissionState.TurnedIn),
            Entry("topic-not-submitted", topicId: "t1", submission: SubmissionState.Created),
            Entry("other-topic", topicId: "t2"),
            Entry("no-topic"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: "t1", Status: AssignmentStatusFilter.NotSubmitted, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["topic-not-submitted"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void CombinedCourseAndTopicFilter()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("c1-t1", courseId: "c1", topicId: "t1"),
            Entry("c2-t1", courseId: "c2", topicId: "t1"),
            Entry("c1-other", courseId: "c1", topicId: "t2"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: "c1", TopicId: "t1", Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["c1-t1"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void AllFiltersReturnEverything()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("a"),
            Entry("b", submission: SubmissionState.TurnedIn),
            Entry("c", dueAt: Now.AddDays(-1)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(3, result.Count);
    }

    // ---- topic filter ------------------------------------------------------

    [Fact]
    public void EmptyTopicIdMeansWorksWithoutTopic()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("with-topic", topicId: "t1"),
            Entry("without-topic"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: "", Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["without-topic"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void NullTopicIdMeansAllTopics()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("with-topic", topicId: "t1"),
            Entry("without-topic"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void UnknownTopicIdMatchesNothing()
    {
        var entries = new List<AssignmentFilterEntry> { Entry("with-topic", topicId: "t1") };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: "t-missing", Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        Assert.Empty(AssignmentFilterService.Apply(entries, options, Now));
    }

    // ---- status filters ----------------------------------------------------

    [Fact]
    public void NewFilterUsesPublicationDateWithinWindow()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("fresh", creationTime: Now.AddDays(-1)),
            Entry("edge", creationTime: Now.AddDays(-NewAssignmentWindow)),
            Entry("old", creationTime: Now.AddDays(-8)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.New, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        // "новые" filters by publication date (CreationTime), never by due date.
        Assert.Equal(["fresh", "edge"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void NewFilterIgnoresDueDate()
    {
        // Published long ago but due soon: must NOT appear in "новые".
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("old-but-due-soon", creationTime: Now.AddDays(-30), dueAt: Now.AddHours(2)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.New, Sort: AssignmentSortOrder.PublishedDescending);

        Assert.Empty(AssignmentFilterService.Apply(entries, options, Now));
    }

    [Fact]
    public void NewFilterSortsByPublicationDateNewestFirst()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("a", creationTime: Now.AddDays(-3)),
            Entry("b", creationTime: Now.AddDays(-1)),
            Entry("c", creationTime: Now.AddDays(-2)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.New, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["b", "c", "a"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void NotSubmittedIncludesWorksWithoutSubmission()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("no-state", submission: null),
            Entry("created", submission: SubmissionState.Created),
            Entry("turned-in", submission: SubmissionState.TurnedIn),
            Entry("returned", submission: SubmissionState.Returned),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.NotSubmitted, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["no-state", "created"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void SubmittedFilterIsComplementOfNotSubmitted()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("no-state", submission: null),
            Entry("created", submission: SubmissionState.Created),
            Entry("turned-in", submission: SubmissionState.TurnedIn),
            Entry("returned", submission: SubmissionState.Returned),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.Submitted, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["turned-in", "returned"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void OverdueFilterRequiresDueDateInThePastAndNotSubmitted()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("overdue", dueAt: Now.AddDays(-2), submission: SubmissionState.Created),
            Entry("overdue-no-state", dueAt: Now.AddDays(-2), submission: null),
            Entry("submitted-late", dueAt: Now.AddDays(-2), submission: SubmissionState.TurnedIn),
            Entry("future-deadline", dueAt: Now.AddDays(2)),
            Entry("no-deadline"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.Overdue, Sort: AssignmentSortOrder.DueDateAscending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["overdue", "overdue-no-state"], result.Select(e => e.Source.Id));
    }

    // ---- sorting -----------------------------------------------------------

    [Fact]
    public void DueDateAscendingPutsWorksWithoutDeadlineLast()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("no-deadline"),
            Entry("later", dueAt: Now.AddDays(5)),
            Entry("sooner", dueAt: Now.AddDays(1)),
            Entry("no-deadline-2"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.DueDateAscending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["sooner", "later", "no-deadline", "no-deadline-2"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void DueDateDescendingOrder()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("sooner", dueAt: Now.AddDays(1)),
            Entry("later", dueAt: Now.AddDays(5)),
            Entry("no-deadline"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.DueDateDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["later", "sooner", "no-deadline"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void PublishedSortNeverMixesInDueDate()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("old-far-deadline", creationTime: Now.AddDays(-10), dueAt: Now.AddDays(30)),
            Entry("fresh-near-deadline", creationTime: Now.AddHours(-1), dueAt: Now.AddHours(1)),
            Entry("mid", creationTime: Now.AddDays(-3)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["fresh-near-deadline", "mid", "old-far-deadline"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void PublishedAscendingOrder()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("b", creationTime: Now.AddDays(-1)),
            Entry("a", creationTime: Now.AddDays(-2)),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedAscending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal(["a", "b"], result.Select(e => e.Source.Id));
    }

    [Fact]
    public void EntriesWithoutTopicGetNullTopicName()
    {
        var entries = new List<AssignmentFilterEntry>
        {
            Entry("with-topic", topicId: "t1", topicName: "Алгебра"),
            Entry("without-topic"),
        };
        var options = new AssignmentFilterOptions(
            CourseId: null, TopicId: null, Status: AssignmentStatusFilter.All, Sort: AssignmentSortOrder.PublishedDescending);

        var result = AssignmentFilterService.Apply(entries, options, Now);

        Assert.Equal("Алгебра", Assert.Single(result, e => e.Source.Id == "with-topic").TopicName);
        Assert.Null(Assert.Single(result, e => e.Source.Id == "without-topic").TopicName);
    }

    private static int NewAssignmentWindow => AssignmentFilterService.NewAssignmentWindowDays;
}
