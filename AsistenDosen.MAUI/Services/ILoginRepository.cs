using AsistenDosen.Maui.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.Services
{
    public interface ILoginRepository
    {
        Task<User> Login(string username, string password);

    }
}
