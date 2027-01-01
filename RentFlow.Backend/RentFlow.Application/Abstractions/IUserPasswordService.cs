using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Abstractions
{
    public interface IUserPasswordService
    {
        string Hash(string password);
        bool Verify(string passwordHash, string password);
    }
}
