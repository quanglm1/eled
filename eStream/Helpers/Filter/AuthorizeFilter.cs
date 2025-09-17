using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace eStream.Common.CommonClass
{
    public class AuthorizeFilter : AuthorizeAttribute
    {
        public const string TOKEN_KEY = "AuthenticationToken";

        public AuthorizeFilter() : base()
        {

        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            return base.AuthorizeCore(httpContext);
        }

        public override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);
            if (filterContext.ActionDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true))
            {
                return;
            }
            else
            {
                if (!filterContext.HttpContext.User.Identity.IsAuthenticated)
                {
                    if (filterContext.HttpContext.Request.IsAjaxRequest())
                    {
                        throw new BusinessException("Bạn không được cấp quyền thao tác chức năng");
                    }
                    throw new UnauthorizedAccessException();
                }
            }
        }
    }
}