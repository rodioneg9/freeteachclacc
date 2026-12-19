# Classroom Submission API Limitation

**Project:** FreeTeachClass Beta  
**Subject:** `courses.courseWork.studentSubmissions.turnIn` API limitation  
**Audience:** Developers of independent Google Classroom clients  
**Status:** Observed limitation, not a universal API deprecation

---

## Overview

FreeTeachClass Beta does not implement direct assignment submission through the Google Classroom API method `courses.courseWork.studentSubmissions.turnIn`. This document explains why, and serves as guidance for developers of other independent Google Classroom clients who may encounter the same restriction.

---

## The API method

`courses.courseWork.studentSubmissions.turnIn` is used to turn in (submit) student work in Google Classroom.

According to Google's official documentation, this request can only be made under two conditions:

1. The request must be made by the student who owns the specified `StudentSubmission`.
2. The request must be made by the Developer Console project that created the corresponding `CourseWork` item (or applicable add-on attachment).

Official documentation:  
https://developers.google.com/workspace/classroom/reference/rest/v1/courses.courseWork.studentSubmissions/turnIn

Additional guide:  
https://developers.google.com/workspace/classroom/guides/manage-coursework

---

## OAuth scopes vs. Developer Project ownership

The required OAuth scope for this operation is:

```
https://www.googleapis.com/auth/classroom.coursework.me
```

**However, having this scope does not guarantee permission to turn in arbitrary assignments.**

The scope grants the relevant authorization category, but it does **not** override the Developer Project ownership restriction. If an assignment (`CourseWork`) was created by a different Google Cloud project (Developer Console project), a third-party application generally **cannot** use its own OAuth client to turn in that student's submission. Google may respond with `PERMISSION_DENIED`.

This means:

- The required OAuth scope alone is insufficient.
- Adding more OAuth scopes does not remove the Developer Project ownership restriction.
- Re-authenticating the user does not change which Developer Project created the original `CourseWork`.
- Writing more code around the `turnIn` request cannot bypass Google's server-side permission checks.

---

## `ProjectPermissionDenied` is not always a coding error

When a third-party client calls `turnIn` on a `CourseWork` item it did not create, Google may respond with `PERMISSION_DENIED` (or `403`). This should be investigated as a **project-level API permission/access restriction**, not automatically treated as a coding error, missing scope, or UI bug.

Google documents other possible permission and access errors as well. Not every `PERMISSION_DENIED` response is caused by Developer Project ownership. Developers should inspect the specific error response and context.

---

## When `turnIn` may legitimately work

`turnIn` may work when the calling application's own Google Cloud project (Developer Console project) is the same project that created the corresponding `CourseWork` item. For example:

- An educational institution's own LMS that creates assignments via its own Google Cloud project and later turns them in.
- A teacher-facing tool where the same Cloud project both creates coursework and submits student work on behalf of students.

Another project may have different access permissions and must verify its own situation. Do not claim that `turnIn` is universally unavailable for every Google Classroom API project.

---

## Why this cannot be fixed through ordinary application-side changes

Implementing a universal "Submit" button would not solve the underlying problem:

1. The application could display a submission button, but the API call could still be rejected with `PERMISSION_DENIED`.
2. Users could believe their work was submitted when it was not.
3. Retrying the same restricted API request would not solve the underlying permission issue.
4. Rewriting HTTP requests, changing UI code, adding OAuth scopes, or introducing another API wrapper does not grant additional project-level permissions.

Developers should verify their own Google Cloud project and intended API use case **before** investing substantial time in submission UI and upload infrastructure. They should test the required operation in their own authorized environment first.

---

## Recommended user experience

For an independent third-party Google Classroom client, the recommended approach is:

1. **Do not present a universal "Submit" or "Turn In" button** for arbitrary assignments.
2. **Redirect users to the official Google Classroom website** for the specific assignment, where they can submit their work directly.
3. The client may still display read-only submission status, existing attachments, grades, and other information returned by read-only API methods where supported.
4. Clearly communicate to users that submission happens on the Google Classroom website, not within the third-party client.

---

## What this document does not claim

- It does not claim that `turnIn` is universally unavailable for every Google Classroom API project. Another project may have different access permissions.
- It does not claim that adding OAuth scopes will bypass the restriction.
- It does not claim that all `PERMISSION_DENIED` responses are caused by Developer Project ownership.

FreeTeachClass Beta applies this restriction specifically because it is an independent third-party client whose OAuth project is not the creator of arbitrary user coursework.

---
