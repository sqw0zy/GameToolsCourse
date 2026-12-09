using System;
using UnityEngine;
 
namespace Course.EditorTools
{
    public enum ValidationSeverity
    {
        Info,
        Warning,
        Error
    }
 
    public sealed class ValidationIssue
    {
        public ValidationSeverity Severity { get; }
        public string Message { get; }
        public UnityEngine.Object Context { get; }
        public Action Fix { get; }
        public bool CanFix => Fix != null;
 
        public ValidationIssue(ValidationSeverity severity,
            string message, UnityEngine.Object context,
            Action fix = null)
        {
            Severity = severity;
            Message = message;
            Context = context;
            Fix = fix;
        }
 
        public override string ToString()
        {
            return $"[{Severity}] {Message}";
        }
    }
}