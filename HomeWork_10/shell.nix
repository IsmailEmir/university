
{ pkgs ? import <nixpkgs> {} }:

pkgs.mkShell {
  packages = with pkgs; [
    dotnet-sdk_10
    fontconfig
    libx11
    libice
    libsm
    libxext
    libxrender
    libxi
    libxrandr
    libxcursor
    libxfixes
    libxcb
  ];

  shellHook = ''
    export LD_LIBRARY_PATH="${pkgs.lib.makeLibraryPath [
      pkgs.fontconfig.lib
      pkgs.libx11
      pkgs.libice
      pkgs.libsm
      pkgs.libxext
      pkgs.libxrender
      pkgs.libxi
      pkgs.libxrandr
      pkgs.libxcursor
      pkgs.libxfixes
      pkgs.libxcb
    ]}:''${LD_LIBRARY_PATH:-}"
  '';
}
