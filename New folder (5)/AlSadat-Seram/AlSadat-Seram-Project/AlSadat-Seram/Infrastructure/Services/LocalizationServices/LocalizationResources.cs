using System.Collections.Generic;

namespace Infrastructure.Services.LocalizationServices
{
    /// <summary>
    /// key -> (Arabic, English). Add entries here module-by-module as you migrate
    /// controllers/services to use MessageKey instead of literal strings.
    /// Keys are namespaced by module ("Supplier.", "Auth.", "Common.") to avoid collisions.
    /// </summary>
    internal static class LocalizationResources
    {
        public static readonly Dictionary<string, (string Ar, string En)> Messages = new()
        {
            // ---- Common / cross-cutting (used by ExceptionHandlingMiddleware) ----
            ["Common.ServerError"] = ("حدث خطأ في الخادم. حاول مرة أخرى لاحقًا", "An internal server error occurred. Please try again later."),
            ["Common.NotFound"] = ("العنصر غير موجود", "Resource not found"),
            ["Common.Unauthorized"] = ("الرجاء تسجيل الدخول اولا", "Please log in first"),
            ["Common.BadRequest"] = ("طلب غير صالح", "Bad request"),
            ["Common.Required"] = ("الخانة دي مطلوبة", "This field is required"),
            ["Common.TooLong"] = ("النص ده أطول من المسموح", "This text is too long"),
            ["Common.InvalidValue"] = ("القيمة دي مش من الاختيارات المسموحة", "This value is not one of the allowed choices"),
            ["Common.DataConflict"] = ("تعارض في البيانات", "Data conflict"),
            ["Common.ConcurrencyConflict"] = ("حد تاني عدّل البيانات دي قبلك. حدّث الصفحة وحاول تاني", "Someone else changed this data first. Refresh the page and try again."),
            ["Common.ValidationFailed"] = ("البيانات المدخلة غير صالحة", "The submitted data is invalid"),
            ["Common.InvalidBody"] = ("صيغة البيانات المرسلة غير صحيحة", "The request data is malformed"),
            ["Common.MethodNotAllowed"] = ("طريقة الطلب غير مسموحة", "This request method is not allowed"),
            ["Common.UnsupportedMediaType"] = ("نوع البيانات المرسلة غير مدعوم", "This content type is not supported"),
            ["Common.TooManyRequests"] = ("عدد الطلبات كبير. حاول مرة أخرى بعد قليل", "Too many requests. Please try again shortly."),
            // add inside the Messages dictionary
            ["Common.PermissionDenied"] = ("ليس لديك الصلاحية للقيام بهذا الإجراء", "You do not have permission to perform this action"),
            ["Common.ModuleNotAssigned"] = ("ليس لديك صلاحية الوصول لهذا القسم", "You do not have access to this module"),
            ["Auth.UserNotFound"] = ("المستخدم غير موجود", "User not found"),
            ["Auth.InvalidCredentials"] =
    ("بيانات الدخول غير صحيحة", "Invalid credentials"),

            ["Auth.AccountLocked"] =
    ("تم قفل الحساب مؤقتًا بسبب محاولات دخول متكررة",
     "Account temporarily locked"),

            ["Auth.LoggedOut"] =
    ("تم تسجيل الخروج بنجاح",
     "Logged out successfully"),

            ["Auth.LoggedOutAllDevices"] =
    ("تم تسجيل الخروج من جميع الأجهزة",
     "Logged out from all devices"),

            ["Auth.RoleNotAssignable"] =
    ("لا يمكن إسناد هذا الدور",
     "This role cannot be assigned"),

            ["Auth.PasswordChangeRequired"] = ("يجب تغيير كلمة المرور الأولى قبل استخدام النظام", "You must change your initial password before using the system"),
            ["Role.AdminAssignmentForbidden"] = ("تعديل بيانات مدير النظام متاح لمدير النظام فقط", "Only a system administrator can change an administrator"),
            ["Auth.SessionExpired"] = ("الجلسة خلصت، ادخل تاني", "Your session has ended, please sign in again"),
            // Permissions and categories (M1-S3, contract M1 §3.1)
            ["Permission.Unknown"] = ("الصلاحية دي مش موجودة", "Unknown permission"),
            ["Permission.CannotGrantUnheld"] = ("مينفعش تدّي صلاحية مش عندك", "You can't grant a permission you don't have"),
            ["Permission.BaselineCannotBeRevoked"] = ("الصلاحيات الأساسية مبتتشالش", "Basic permissions can't be removed"),
            ["Permission.Saved"] = ("الصلاحيات اتحفظت", "Permissions saved"),
            ["Permission.AlreadyHeld"] = ("الصلاحية دي عندك أصلًا", "You already have this permission"),
            ["Permission.RequestSent"] = ("الطلب راح لمركز الموافقات، وهيجيلك إشعار لما يتردّ عليه", "Your request went to the approvals center; you'll be notified of the answer"),
            ["Permission.RequestCard"] = ("الموافقة هتزوّد الصلاحية دي للطالب: {0}", "Approving grants the requester this permission: {0}"),
            ["Permission.RequestCardSensitive"] = ("صلاحية حساسة ▲ · الموافقة هتزوّدها للطالب: {0}", "Sensitive permission ▲ · approving grants it to the requester: {0}"),
            ["PermissionAction.View"] = ("عرض", "View"),
            ["PermissionAction.Create"] = ("إضافة", "Create"),
            ["PermissionAction.Update"] = ("تعديل", "Update"),
            ["PermissionAction.Delete"] = ("حذف", "Delete"),
            ["PermissionAction.Confirm"] = ("تأكيد", "Confirm"),
            ["PermissionAction.Approve"] = ("موافقة", "Approve"),
            ["PermissionAction.Export"] = ("تصدير", "Export"),
            ["PermissionAction.Print"] = ("طباعة", "Print"),
            ["User.NotFound"] = ("المستخدم ده مش موجود", "User not found"),
            ["User.CannotEditSelf"] = ("مينفعش تغيّر صلاحياتك أو فئتك أو كلمة مرورك المؤقتة بنفسك", "You can't change your own permissions, category or temporary password"),
            ["User.CategoryRequired"] = ("لازم تختار فئة", "Choose a category"),
            ["User.CategoryChanged"] = ("الفئة اتغيرت", "Category changed"),
            // Users screen (M1-S4)
            ["Users.Title"] = ("المستخدمين", "Users"),
            ["Users.Column.fullName"] = ("الاسم", "Name"),
            ["Users.Column.login"] = ("اسم الدخول", "Sign-in"),
            ["Users.Column.userType"] = ("النوع", "Type"),
            ["Users.Column.category"] = ("الفئة", "Category"),
            ["Users.Column.status"] = ("الحالة", "Status"),
            ["Users.Column.lastLoginAt"] = ("آخر دخول", "Last sign-in"),
            ["Users.Filter.Search"] = ("البحث", "Search"),
            ["UserType.Employee"] = ("موظف", "Employee"),
            ["UserType.Representative"] = ("مندوب", "Sales rep"),
            ["UserType.Customer"] = ("عميل", "Customer"),
            ["UserType.Plumber"] = ("سبّاك", "Plumber"),
            ["UserStatus.Active"] = ("نشط", "Active"),
            ["UserStatus.Suspended"] = ("موقوف", "Suspended"),
            ["User.SuperAdmin"] = ("مسؤول النظام · كل الصلاحيات", "Administrator · all permissions"),
            ["User.CannotSuspendSelf"] = ("مينفعش توقف حسابك", "You can't suspend your own account"),
            ["User.CannotSuspendSuperAdmin"] = ("مسؤول النظام الرئيسي مبيتوقفش", "The main administrator can't be suspended"),
            ["User.SuperAdminOnly"] = ("حساب مسؤول النظام بيتعدّل من مسؤول نظام بس", "Only an administrator can change an administrator's account"),
            ["User.AlreadySuspended"] = ("الحساب ده موقوف أصلًا", "This account is already suspended"),
            ["User.NotSuspended"] = ("الحساب ده مش موقوف", "This account isn't suspended"),
            ["User.DeletedInModule"] = ("الحساب ده اتمسح من شاشة الموظفين أو المناديب، ومبيرجعش من هنا", "This account was deleted from the employees or sales reps screen and can't be reactivated here"),
            ["User.SuspendReasonRequired"] = ("اكتب سبب الإيقاف", "Enter the reason for suspending"),
            ["User.Suspended"] = ("الحساب اتوقف", "Account suspended"),
            ["User.Reactivated"] = ("الحساب رجع", "Account reactivated"),
            ["User.SessionsRevoked"] = ("خرج من كل الأجهزة", "Signed out of every device"),
            ["Audit.SessionsRevoked"] = ("خرّج المستخدم من كل الأجهزة", "Signed the user out of every device"),
            ["Auth.WrongPassword"] = ("كلمة المرور الحالية غلط", "The current password is wrong"),
            ["Auth.PasswordChanged"] = ("كلمة المرور اتغيرت", "Password changed"),
            ["Password.TooShort"] = ("كلمة المرور لازم تبقى {0} حروف على الأقل", "The password must be at least {0} characters"),
            ["Password.RequiresDigit"] = ("كلمة المرور لازم يبقى فيها رقم", "The password must contain a digit"),
            ["Password.RequiresLower"] = ("كلمة المرور لازم يبقى فيها حرف إنجليزي صغير", "The password must contain a lowercase letter"),
            ["Password.Invalid"] = ("كلمة المرور مش ماشية مع القواعد", "The password doesn't meet the rules"),
            ["User.UserNameTaken"] = ("اسم المستخدم ده مستخدم قبل كده", "This username is already taken"),
            ["User.PhoneTaken"] = ("رقم الموبايل ده متسجل لحساب تاني", "This phone number belongs to another account"),
            ["User.EmailTaken"] = ("الإيميل ده متسجل لحساب تاني", "This email belongs to another account"),
            ["User.InvalidUserName"] = ("اسم المستخدم يتكتب بحروف إنجليزي وأرقام و . - _ @ + بس", "A username uses English letters, digits and . - _ @ + only"),
            ["User.InvalidPhone"] = ("رقم الموبايل مش صحيح", "The phone number is not valid"),
            ["User.InvalidEmail"] = ("الإيميل مش صحيح", "The email is not valid"),
            ["Me.Saved"] = ("بياناتك اتحفظت", "Your details were saved"),
            ["Me.SavedSignedOut"] = ("بياناتك اتحفظت. ادخل تاني باسم الدخول الجديد", "Your details were saved. Sign in again with the new sign-in details"),
            ["Preferences.Saved"] = ("الإعدادات اتحفظت", "Settings saved"),
            ["User.TemporaryPasswordCreated"] = ("اتعملت كلمة مرور مؤقتة", "Temporary password created"),
            ["Audit.TemporaryPasswordCreated"] = ("عمل كلمة مرور مؤقتة للمستخدم", "Created a temporary password for the user"),
            ["Auth.ResetRequested"] = ("اتبعت. لو الحساب موجود، هيتواصل معاك مسؤول النظام بكلمة مرور مؤقتة. أول ما تدخل بيها هيطلب منك تغيّرها.", "Sent. If the account exists, your administrator will contact you with a temporary password. You'll be asked to change it at first sign-in."),
            ["PasswordReset.Reason"] = ("نسيت كلمة المرور", "Forgot the password"),
            ["PasswordReset.CardTitle"] = ("{0} · نسي كلمة المرور", "{0} · forgot the password"),
            ["PasswordReset.CardDetails"] = ("بيدخل بـ {0}", "Signs in with {0}"),
            ["PasswordReset.UseUserPage"] = ("اعمل كلمة مرور مؤقتة من صفحة المستخدم", "Create a temporary password from the user's page"),
            ["User.DeletedReason"] = ("اتمسح من شاشة الموظفين أو المناديب", "Deleted from the employees or sales reps screen"),
            ["Audit.UserPermissionsChanged"] = ("غيّر صلاحيات المستخدم", "Changed the user's permissions"),
            ["Audit.UserCategoryChanged"] = ("غيّر فئة المستخدم", "Changed the user's category"),
            ["Category.NotFound"] = ("الفئة دي مش موجودة", "Category not found"),
            ["Category.NameTaken"] = ("فيه فئة بنفس الاسم", "A category with this name already exists"),
            ["Category.InUse"] = ("مينفعش تمسح فئة عليها مستخدمين ({0})", "A category with users ({0}) can't be deleted"),
            ["Category.CannotEditOwn"] = ("مينفعش تعدّل الفئة اللي إنت عليها", "You can't edit your own category"),
            ["Category.Saved"] = ("الفئة اتحفظت", "Category saved"),
            ["Category.Deleted"] = ("الفئة اتمسحت", "Category deleted"),
            ["Audit.CategoryPermissionsChanged"] = ("غيّر صلاحيات الفئة", "Changed the category's permissions"),
            ["Journal.AccountNotPostable"] = ("فيه حساب في القيد مقفول أو حساب أب، ومينفعش يتقيد عليه", "A line hits an inactive or parent account, which can't take entries"),
            ["Journal.EntryNotFound"] = ("القيد ده مش موجود", "Journal entry not found"),
            ["Journal.NotPosted"] = ("القيد لسه مترحّلش، فمينفعش يتعكس", "The entry isn't posted yet, so it can't be reversed"),
            ["Journal.AlreadyReversed"] = ("القيد ده اتعكس قبل كده", "This entry has already been reversed"),
            ["Journal.CannotReverseReversal"] = ("ده قيد عكسي، ومينفعش يتعكس تاني", "This is a reversal entry and can't be reversed"),

            // Approvals (F7)
            ["Approval.NotFound"] = ("الطلب ده مش موجود", "Approval request not found"),
            ["Approval.AlreadyDecided"] = ("الطلب ده اتاخد فيه قرار خلاص", "This request has already been decided"),
            ["Approval.OwnRequest"] = ("مينفعش توافق أو ترفض طلب انت اللي طلبته", "You can't decide your own request"),
            ["Approval.NotAllowed"] = ("معندكش صلاحية تقرر في النوع ده من الطلبات", "You aren't allowed to decide this type of request"),
            ["Approval.ReasonRequired"] = ("لازم تكتب السبب، ولحد 500 حرف", "A reason is required, up to 500 characters"),
            ["Approval.AlreadyPending"] = ("فيه طلب لنفس الحاجة لسه مستني قرار", "A request for this is already waiting for a decision"),
            ["Approval.NotRequester"] = ("اللي طلب الطلب بس هو اللي يقدر يسحبه", "Only the requester can withdraw this request"),
            ["Approval.TypeMismatch"] = ("الطلب ده من نوع تاني", "This request is of a different type"),
            ["Approval.Submitted"] = ("الطلب اتبعت لمركز الموافقات", "The request was sent to the approvals center"),
            ["Approval.Approved"] = ("اتوافق على الطلب", "The request was approved"),
            ["Approval.Rejected"] = ("الطلب اترفض", "The request was rejected"),
            ["Approval.Withdrawn"] = ("الطلب اتسحب", "The request was withdrawn"),

            // Approval type labels (F7), used inside notifications
            ["ApprovalType.SalesInvoiceCancel"] = ("إلغاء فاتورة بيع", "Sales invoice cancellation"),
            ["ApprovalType.PurchaseInvoiceCancel"] = ("إلغاء فاتورة شراء", "Purchase invoice cancellation"),
            ["ApprovalType.PointsToPlumber"] = ("تحويل نقاط لسبّاك", "Points transfer to a plumber"),
            ["ApprovalType.TreasuryConfirmation"] = ("تأكيد خزنة", "Treasury confirmation"),
            ["ApprovalType.Leave"] = ("إجازة", "Leave"),
            ["ApprovalType.Loan"] = ("قرض", "Loan"),
            ["ApprovalType.PermissionRequest"] = ("طلب صلاحية", "Permission request"),
            ["ApprovalType.PasswordReset"] = ("نسيت كلمة السر", "Password reset"),

            // Notifications (F8)
            ["Notification.NotFound"] = ("الإشعار ده مش موجود", "Notification not found"),
            ["Notification.CannotMute"] = ("طلبات الموافقة وتغيير الصلاحيات مينفعش تتقفل", "Approval requests and permission changes can't be turned off"),
            ["Notification.ApprovalRequested"] = ("{0} بعت طلب: {1}", "{0} sent a request: {1}"),
            ["Notification.ApprovalApproved"] = ("{0} وافق على طلبك: {1}", "{0} approved your request: {1}"),
            ["Notification.ApprovalRejected"] = ("{0} رفض طلبك: {1} · السبب: {2}", "{0} rejected your request: {1} · Reason: {2}"),
            ["Notification.Someone"] = ("حد", "Someone"),
            ["Notification.PermissionsChanged"] = ("{0} غيّر صلاحياتك", "{0} changed your permissions"),
            ["Notification.PasswordResetRequested"] = ("{0} نسي كلمة المرور", "{0} forgot their password"),
            // Printing (F12)
            ["Print.PrintedBy"] = ("طبعها {0} · {1}", "Printed by {0} · {1}"),
            ["Print.PageOf"] = ("صفحة {0} من {1}", "Page {0} of {1}"),
            ["Print.CommercialRegister"] = ("س.ت {0}", "C.R. {0}"),
            ["Print.TaxCard"] = ("بطاقة ضريبية {0}", "Tax card {0}"),
            ["Print.Template.CustomerInvoice"] = ("فاتورة بيع", "Sales invoice"),
            ["Print.Template.WarehouseIssueNote"] = ("إذن صرف مخزن", "Warehouse issue note"),
            // Export (F10)
            ["Export.TooManyRows"] = ("التصدير ممكن لحد ٥٠٠٠ صف بس. ضيّق الفلاتر وجرّب تاني", "Exports are limited to 5,000 rows. Narrow the filters and try again"),
            ["Export.ExportedBy"] = ("صدّره {0} · {1}", "Exported by {0} · {1}"),
            ["Export.Total"] = ("الإجمالي", "Total"),
            ["Export.UnknownColumn"] = ("العمود «{0}» مش موجود في الجدول ده", "The column «{0}» isn't in this table"),
            // Files (F11)
            ["File.Empty"] = ("الملف فاضي", "The file is empty"),
            ["File.TooLarge"] = ("الملف أكبر من ١٠ ميجا", "The file is larger than 10 MB"),
            ["File.TypeNotAllowed"] = ("نوع الملف ده مش مسموح هنا", "This file type isn't allowed here"),
            ["File.NotFound"] = ("الملف ده مش موجود", "File not found"),
            // Import (FE-S4)
            ["Import.NotExcel"] = ("الملف لازم يكون Excel بصيغة xlsx", "The file must be an Excel workbook (.xlsx)"),
            ["Import.MissingColumns"] = ("الملف ناقصه أعمدة: {0}. نزّل النموذج واستخدمه", "The file is missing columns: {0}. Download the template and use it"),
            ["Import.NoRows"] = ("الملف مفيهوش صفوف", "The file has no rows"),
            ["Import.TooManyRows"] = ("الملف فيه أكتر من ٥٠٠٠ صف. قسّمه على كذا ملف", "The file has more than 5,000 rows. Split it into several files"),
            ["Import.NothingValid"] = ("مفيش ولا صف سليم يتضاف", "There are no valid rows to add"),
            ["Import.NoErrors"] = ("الملف مفيهوش أخطاء", "The file has no errors"),
            ["Import.Required"] = ("{0} إجباري", "{0} is required"),
            ["Import.TooLong"] = ("أطول من {0} حرف", "Longer than {0} characters"),
            ["Import.NotANumber"] = ("لازم يكون رقم", "Must be a number"),
            ["Import.NotAWholeNumber"] = ("لازم يكون رقم صحيح من غير كسور", "Must be a whole number"),
            ["Import.OutOfRange"] = ("لازم بين {0} و{1}", "Must be between {0} and {1}"),
            ["Import.DuplicateInFile"] = ("متكرر في الملف (زي صف {0})", "Repeated in the file (same as row {0})"),
            ["Import.ErrorsHeader"] = ("الأخطاء", "Errors"),
            // ---- Example: Supplier module (add the rest as you migrate it) ----
            // ["Supplier.DuplicatePhone"] = ("رقم الهاتف مستخدم بالفعل", "Phone number already in use"),
        };
    }
}