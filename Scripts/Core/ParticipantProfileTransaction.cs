using System;
using System.Threading.Tasks;

namespace SignalFront;
// The metadata file is the commit point. Keep the prior credential available for
// rollback until that write succeeds; callers publish in-memory changes afterward.
public static class ParticipantProfileTransaction
{
    public static async Task Commit(string oldReference,string newReference,string newKey,
        Func<string,Task<string>> read,Func<string,string,Task> write,Func<string,Task> delete,Action persist)
    {
        if(newReference!=""&&newReference==oldReference)throw new ArgumentException("Use a fresh credential reference.");
        string oldKey=oldReference==""?"":await read(oldReference);
        bool attemptedNew=false,attemptedDelete=false;
        try
        {
            if(newReference!=""){attemptedNew=true;await write(newReference,newKey);}
            if(oldReference!=""){attemptedDelete=true;await delete(oldReference);}
            persist();
        }
        catch(Exception original)
        {
            Exception? rollbackError=null;
            if(attemptedDelete&&oldKey!="")try{await write(oldReference,oldKey);}catch(Exception e){rollbackError=e;}
            if(attemptedNew)try{await delete(newReference);}catch(Exception e){rollbackError??=e;}
            if(rollbackError!=null)throw new InvalidOperationException("Credential rollback failed.",new AggregateException(original,rollbackError));
            throw;
        }
    }
}
