/** One user in the admin list (GET /api/admin/users). */
export interface AdminUser {
  id: number;
  fullName: string;
  email: string;
  city: string | null;
  isAdmin: boolean;
  isEnabled: boolean;
  isVerified: boolean;
  profileImageUrl: string | null;
  createdAtUtc: string;
}