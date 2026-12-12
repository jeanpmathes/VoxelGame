### New Rules

 Rule ID  | Category | Severity | Notes                                                                                              
----------|----------|----------|----------------------------------------------------------------------------------------------------
 MVGA0001 | Usage    | Warning  | Prefer ToStringFast() over ToString() for enums.                                                   
 MVGA0002 | Usage    | Warning  | Prefer ToStringFast() in string interpolation for enums.                                           
 MVGA0003 | Usage    | Warning  | The LateInitialization attribute must be used on non-nullable properties.                          
 MVGA0004 | Usage    | Warning  | Hidden fields (created by generators) should not be used outside of generated code.                
 MVGA0005 | Usage    | Warning  | The GenerateRecord attribute must be applied to non-generic interfaces with a supported base type. 
 MVGA0006 | Usage    | Warning  | The Constructible attribute must be applied to supported constructors.                             
 MVGA0007 | Usage    | Warning  | The GenerateMeasure attribute must be applied to static Unit properties.                           
 MVGA0008 | Usage    | Warning  | The ValueSemantics attribute cannot be applied to structs with properties.                         
 MVGA0009 | Usage    | Error    | Arguments for parameters marked with StaticDelegateOnly must be static delegates.                  
 MVGA0010 | Usage    | Warning  | Hosted property fields must be static readonly, end with Property, and be protected or private.    
 MVGA0011 | Usage    | Error    | Methods marked with StaticInitializationOnly must be called during static initialization.          
 MVGA0012 | Usage    | Error    | Arguments for parameters marked with VariableOnly must be local variables, parameters, or this.    
