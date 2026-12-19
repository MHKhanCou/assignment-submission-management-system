// Mirrors the DTOs exposed by the ASP.NET Core API.
// Enums are serialized by name (JsonStringEnumConverter), so they are string unions here.

export type UserRole = "Admin" | "Teacher" | "Student";

export type AssignmentStatus = "Draft" | "Published" | "Closed";

export type SubmissionStatus =
  | "Submitted"
  | "Late"
  | "UnderReview"
  | "Graded"
  | "ReturnedForResubmission";

export interface User {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  createdAt: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: User;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface SchoolClass {
  id: string;
  name: string;
  section: string;
  academicYear: string;
}

export interface Subject {
  id: string;
  name: string;
  code: string;
}

export interface TeachingAllocation {
  id: string;
  schoolClassId: string;
  schoolClassName: string;
  subjectId: string;
  subjectName: string;
  teacherId: string;
  teacherName: string;
}

export interface Enrollment {
  id: string;
  schoolClassId: string;
  schoolClassName: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
}

export interface Assignment {
  id: string;
  title: string;
  description: string;
  schoolClassId: string;
  schoolClassName: string;
  subjectId: string;
  subjectName: string;
  teacherId: string;
  teacherName: string;
  deadline: string;
  maxMarks: number;
  status: AssignmentStatus;
  allowLateSubmission: boolean;
  allowResubmission: boolean;
  createdAt: string;
  submissionCount: number;
}

export interface Submission {
  id: string;
  assignmentId: string;
  assignmentTitle: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
  answerText: string;
  submittedAt: string;
  updatedAt: string | null;
  status: SubmissionStatus;
  marks: number | null;
  maxMarks: number;
  feedback: string | null;
  gradedByTeacherName: string | null;
  gradedAt: string | null;
}

/** The student view: assignment plus that student's own submission state. */
export interface StudentAssignment {
  id: string;
  title: string;
  description: string;
  schoolClassName: string;
  subjectName: string;
  teacherName: string;
  deadline: string;
  maxMarks: number;
  allowLateSubmission: boolean;
  allowResubmission: boolean;
  isPastDeadline: boolean;
  canSubmit: boolean;
  mySubmission: Submission | null;
}

/** One unit of content inside a course offering (a cohort + course pair). */
export interface Lesson {
  id: string;
  schoolClassId: string;
  schoolClassName: string;
  subjectId: string;
  subjectName: string;
  teacherId: string;
  teacherName: string;
  title: string;
  contentMarkdown: string;
  orderIndex: number;
  isPublished: boolean;
  createdAt: string;
  updatedAt: string | null;
  isCompletedByMe: boolean;
  completionCount: number;
}

/** The signed-in student's progress through one course offering. */
export interface CourseProgress {
  schoolClassId: string;
  schoolClassName: string;
  subjectId: string;
  subjectName: string;
  teacherName: string;
  totalLessons: number;
  completedLessons: number;
  percentComplete: number;
}
