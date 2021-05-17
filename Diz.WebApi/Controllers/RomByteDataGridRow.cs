using System.Collections.Generic;
using System.Web.Http;

namespace Diz.WebApi.Controllers
{
    public class RomByteDataGridRowController : ApiController
    {
        public string Get()
        {
            return "Welcome To Web API";
        }

        public List<string> Get(int Id)
        {
            return new List<string>
            {
                "Data1",
                "Data2"
            };
        }
    }
}