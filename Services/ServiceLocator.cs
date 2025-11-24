using System;
using Microsoft.Extensions.DependencyInjection;

namespace PIMStreaming.Services
{
    public static class ServiceLocator
    {
        public static IServiceProvider? Provider { get; set; }

        public static T? Get<T>() where T : class
        {
            return Provider?.GetService(typeof(T)) as T;
        }
    }
}