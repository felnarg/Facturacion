export type InternalNotification = {
  internalNotificationId: string;
  notificationType: string;
  severity: string;
  targetRole: string;
  title: string;
  message: string;
  saleId?: string | null;
  productId?: string | null;
  productName: string;
  productCode: string;
  previousStock: number;
  soldQuantity: number;
  resultingStock: number;
  createdAtUtc: string;
  occurredAtColombia: string;
  isRead: boolean;
};

export type InternalNotificationList = {
  notifications: InternalNotification[];
  unreadCount: number;
};

export function canViewInternalNotifications(roles: string[]): boolean {
  return roles.includes("superadmin") || roles.includes("store_manager");
}
