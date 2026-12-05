#pragma once
#include <d2d1_2.h>
#include <d2d1_3.h>
#include <dwrite_3.h>
#include "ColorTextAnalyzer.h"
#include "DWriteTextLayoutAnalysis.h"
#include "DWriteFontSource.h"
#include "DWriteProperties.h"
#include "DWriteFontFace.h"
#include "DWriteFontSet.h"
#include "DWriteFontAxis.h"
#include "DWriteFontAxisAttribute.h"
#include "PathData.h"
#include "GlyphImageFormat.h"
#include "DWriteFallbackFont.h"
#include "DWriteTypographyCollection.h"

using namespace Microsoft::WRL;
using namespace Windows::Foundation;
using namespace Windows::Foundation::Collections;
using namespace Windows::Storage::Streams;
using namespace Windows::Storage;
using namespace CharacterMapCX;

namespace CharacterMapCX
{
	ref class NativeInterop;
	[Windows::Foundation::Metadata::WebHostHidden]
	public delegate void SystemFontSetInvalidated(NativeInterop^ sender, Platform::Object^ args);

    [Windows::Foundation::Metadata::WebHostHidden]
    public ref class NativeInterop sealed
    {
    public:
		virtual ~NativeInterop();
		event SystemFontSetInvalidated^ FontSetInvalidated;

        NativeInterop();

		DWriteTextLayoutAnalysis^ AnalyzeCharacterLayout(DWriteTextLayoutDefinition^ layoutDef);
		DWriteTextLayoutAnalysis^ AnalyzeGlyphLayout(DWriteFontFace^ fontFace, UINT16 glyphIndex);
		[Windows::Foundation::Metadata::DefaultOverload]
		DWriteTextLayoutAnalysis^ AnalyzeCharacter(DWriteFontFace^ fontFace, Platform::String^ text, DWriteTypographyFeatureName feature);
		DWriteTextLayoutAnalysis^ AnalyzeCharacter(DWriteFontFace^ fontFace, Platform::String^ text, DWriteTypographyCollection^ typography);

		IVectorView<PathData^>^ GetPathDatas(DWriteFontFace^ fontFace, const Platform::Array<UINT16>^ glyphIndicies);

		Platform::String^ GetPathData(DWriteFontFace^ fontFace, UINT16 glyphIndicie);

		PathData^ GetGlyphPath(DWriteFontFace^ fontFace, UINT16 glyphIndex, float fontSize);
		[Windows::Foundation::Metadata::DefaultOverload]
		PathData^ GetTextPath(DWriteFontFace^ fontFace, Platform::String^ text, float fontSize, DWriteTypographyFeatureName feature);
		PathData^ GetTextPath(DWriteFontFace^ fontFace, Platform::String^ text, float fontSize, DWriteTypographyCollection^ typography);

		DWriteFontSet^ GetSystemFonts();

		DWriteFallbackFont^ CreateEmptyFallback();

		[Windows::Foundation::Metadata::DefaultOverload]
		DWriteFontSet^ GetFonts(StorageFile^ files);

		DWriteFontSet^ GetFonts(Platform::String^ filePath);

		IVectorView<DWriteFontSet^>^ GetFonts(IVectorView<StorageFile^>^ files);

		IAsyncOperation<bool>^ UnpackWOFFAsync(IBuffer^ buffer, IOutputStream^ stream);

		DWriteFontSet^ GetFonts(Uri^ uri);

		IVectorView<DWriteFontSet^>^ GetFonts(IVectorView<Uri^>^ uris);

		[Windows::Foundation::Metadata::DefaultOverload]
		INT32 GetTypographicGlyph(
			DWriteFontFace^ fontFace,
			Platform::String^ text,
			DWriteTypographyFeatureName feature);

		INT32 GetTypographicGlyph(
			DWriteFontFace^ fontFace,
			Platform::String^ text,
			DWriteTypographyCollection^ typography);

		static void PrepareCoreWindowForClose(Windows::UI::Core::CoreWindow^ coreWindow);

	internal:

		ComPtr<IDWriteTextFormat3> CreateIDWriteTextFormat(
			DWriteFontFace^ fontFace,
			FontWeight weight,
			FontStyle style,
			FontStretch stretch,
			float fontSize);

		static NativeInterop^ _Current;
		ComPtr<IDWriteFactory7> m_dwriteFactory;
		ComPtr<IDWriteFontCollection3> m_fontCollection;
		ComPtr<IDWriteFontSet3> m_systemFontSet;
		ComPtr<ID2D1Factory5> m_d2dFactory;

	private:
		ComPtr<ID2D1DeviceContext1> m_d2dContext;
		DWriteFontSet^ m_appFontSet;
		IAsyncAction^ ListenForFontSetExpirationAsync();
		bool m_isFontSetStale = true;
		CustomFontManager* m_fontManager;
    };
}
