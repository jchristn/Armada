namespace Armada.Harbor
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// The macOS notification center, for a Harbor that runs from its app bundle (the system refuses others, so nothing here is
    /// called outside one). The system asks the person once whether Harbor may notify.
    /// </summary>
    internal static class MacUserNotifications
    {
        private const string _ObjC = "/usr/lib/libobjc.dylib";
        private const string _Framework = "/System/Library/Frameworks/UserNotifications.framework/UserNotifications";
        private const ulong _AlertAndSound = 4 | 2;
        private const ulong _BannerAndList = 16 | 8;
        private const string _UrlKey = "url";
        // Kept for the life of the process: native code holds pointers to them.
        private static readonly AuthorizationAnswer _Authorized = (block, granted, error) => { };
        private static readonly DelegateMethod _Received = Received;
        private static readonly DelegateMethod _WillPresent = WillPresent;
        private static IntPtr _Center = IntPtr.Zero;
        private static Action<string>? _Open;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AuthorizationAnswer(IntPtr block, [MarshalAs(UnmanagedType.I1)] bool granted, IntPtr error);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void DelegateMethod(IntPtr self, IntPtr selector, IntPtr center, IntPtr subject, IntPtr completion);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void PlainBlock(IntPtr block);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OptionsBlock(IntPtr block, ulong options);

        /// <summary>
        /// Connect to the notification center and ask for permission.
        /// </summary>
        /// <param name="open">Opens the address of a clicked notification.</param>
        internal static void Initialize(Action<string> open)
        {
            _Open = open;
            try
            {
                NativeLibrary.Load(_Framework);
                IntPtr center = Send(objc_getClass("UNUserNotificationCenter"), Selector("currentNotificationCenter"));
                if (center == IntPtr.Zero) return;
                Send(center, Selector("setDelegate:"), NewDelegate());
                Send(center, Selector("requestAuthorizationWithOptions:completionHandler:"), _AlertAndSound, NewBlock(Marshal.GetFunctionPointerForDelegate(_Authorized)));
                _Center = center;
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                // The plain notification is shown instead.
            }
        }

        /// <summary>
        /// Show a notification.
        /// </summary>
        /// <param name="title">First line.</param>
        /// <param name="body">Text under it.</param>
        /// <param name="url">Address a click opens, or null.</param>
        /// <returns>False when the notification center is not in use.</returns>
        internal static bool Show(string title, string body, string? url)
        {
            if (_Center == IntPtr.Zero) return false;
            IntPtr content = Send(Send(objc_getClass("UNMutableNotificationContent"), Selector("alloc")), Selector("init"));
            Send(content, Selector("setTitle:"), Text(title));
            Send(content, Selector("setBody:"), Text(body));
            Send(content, Selector("setSound:"), Send(objc_getClass("UNNotificationSound"), Selector("defaultSound")));
            if (url != null) Send(content, Selector("setUserInfo:"), Send(objc_getClass("NSDictionary"), Selector("dictionaryWithObject:forKey:"), Text(url), Text(_UrlKey)));
            IntPtr request = Send(objc_getClass("UNNotificationRequest"), Selector("requestWithIdentifier:content:trigger:"), Text(Guid.NewGuid().ToString("N")), content, IntPtr.Zero);
            Send(_Center, Selector("addNotificationRequest:withCompletionHandler:"), request, IntPtr.Zero);
            Send(content, Selector("release"));
            return true;
        }

        private static void Received(IntPtr self, IntPtr selector, IntPtr center, IntPtr response, IntPtr completion)
        {
            IntPtr content = Send(Send(Send(response, Selector("notification")), Selector("request")), Selector("content"));
            IntPtr url = Send(Send(content, Selector("userInfo")), Selector("objectForKey:"), Text(_UrlKey));
            string? address = url == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(Send(url, Selector("UTF8String")));
            if (address != null) _Open?.Invoke(address);
            Marshal.GetDelegateForFunctionPointer<PlainBlock>(InvokeOf(completion))(completion);
        }

        private static void WillPresent(IntPtr self, IntPtr selector, IntPtr center, IntPtr notification, IntPtr completion)
        {
            Marshal.GetDelegateForFunctionPointer<OptionsBlock>(InvokeOf(completion))(completion, _BannerAndList);
        }

        private static IntPtr NewDelegate()
        {
            IntPtr type = objc_allocateClassPair(objc_getClass("NSObject"), "ArmadaHarborNotificationDelegate", IntPtr.Zero);
            class_addMethod(type, Selector("userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:"), Marshal.GetFunctionPointerForDelegate(_Received), "v@:@@@?");
            class_addMethod(type, Selector("userNotificationCenter:willPresentNotification:withCompletionHandler:"), Marshal.GetFunctionPointerForDelegate(_WillPresent), "v@:@@@?");
            objc_registerClassPair(type);
            return Send(Send(type, Selector("alloc")), Selector("init"));
        }

        // A block without captures: isa, flags, reserved, invoke, descriptor (reserved, size). It is never freed.
        private static IntPtr NewBlock(IntPtr invoke)
        {
            IntPtr descriptor = Marshal.AllocHGlobal(16);
            Marshal.WriteInt64(descriptor, 0, 0);
            Marshal.WriteInt64(descriptor, 8, 32);
            IntPtr block = Marshal.AllocHGlobal(32);
            Marshal.WriteIntPtr(block, 0, NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libSystem.dylib"), "_NSConcreteGlobalBlock"));
            Marshal.WriteInt32(block, 8, 1 << 28);
            Marshal.WriteInt32(block, 12, 0);
            Marshal.WriteIntPtr(block, 16, invoke);
            Marshal.WriteIntPtr(block, 24, descriptor);
            return block;
        }

        private static IntPtr InvokeOf(IntPtr block)
        {
            return Marshal.ReadIntPtr(block, 16);
        }

        private static IntPtr Text(string value)
        {
            return SendText(objc_getClass("NSString"), Selector("stringWithUTF8String:"), value);
        }

        private static IntPtr Selector(string name)
        {
            return sel_registerName(name);
        }

        [DllImport(_ObjC)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(_ObjC)]
        private static extern IntPtr sel_registerName(string name);

        [DllImport(_ObjC)]
        private static extern IntPtr objc_allocateClassPair(IntPtr parent, string name, IntPtr extraBytes);

        [DllImport(_ObjC)]
        private static extern void objc_registerClassPair(IntPtr type);

        [DllImport(_ObjC)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool class_addMethod(IntPtr type, IntPtr selector, IntPtr method, string types);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr argument);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr first, IntPtr second);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr first, IntPtr second, IntPtr third);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector, ulong first, IntPtr second);

        [DllImport(_ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendText(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.LPUTF8Str)] string argument);
    }
}
