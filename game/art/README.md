# Generated art

Everything in this folder is drawn by `tools/BlockOps.AssetGen`. Do not edit
it, nor add files to it: change the generator, then bring the folder up to
date with

    dotnet run --project tools/BlockOps.AssetGen

and import the new files into Godot. A test fails while this folder differs
from what the generator draws.
