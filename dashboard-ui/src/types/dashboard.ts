export type LearnerSegment = 'FREE' | 'PAID';

export interface LearnerProfile {
  learnerId: string;
  name: string;
  grade: string;
  segment: LearnerSegment;
  region: string;
  interests: string[];
}

export interface LearningEvent {
  type: string;
  courseId?: string;
  tag?: string;
  occurredAtUtc: string;
}

export interface CmsBanner {
  title: string;
  message: string;
}

export interface CmsContentBlock {
  id: string;
  heading: string;
  body: string;
  segment: string;
}

export interface CmsDashboardResponse {
  banner?: CmsBanner;
  blocks: CmsContentBlock[];
}

export interface CourseRecommendation {
  courseId: string;
  title: string;
  score: number;
  reasonTags: string[];
}

export interface DashboardMetadata {
  correlationId: string;
  fromCache: boolean;
  errors: string[];
}

export interface DashboardResponse {
  profile?: LearnerProfile;
  recentEvents: LearningEvent[];
  cms?: CmsDashboardResponse;
  recommendations: CourseRecommendation[];
  metadata: DashboardMetadata;
}
