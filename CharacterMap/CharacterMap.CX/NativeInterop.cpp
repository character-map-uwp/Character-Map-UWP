#pragma once
#include "pch.h"
#include "NativeInterop.h"
#include "DWriteTextLayoutAnalysis.h"
#include "DWriteFontSource.h"
#include <string>
#include <algorithm>
#include <mutex>
#include "SVGGeometrySink.h"
#include "PathData.h"
#include "Windows.h"
#include <concurrent_vector.h>
#include <robuffer.h>

using namespace Microsoft::WRL;
using namespace CharacterMapCX;
using namespace Windows::Storage;
using namespace Windows::Storage::Streams;
using namespace Platform::Collections;
using namespace Windows::Foundation::Numerics;
using namespace concurrency;

NativeInterop^ NativeInterop::_Current = nullptr;

NativeInterop::NativeInterop()
{
	m_dwriteFactory = CompositionDeviceManager::GetDWriteFactory();
	m_d2dFactory = CompositionDeviceManager::GetD2DFactory();
	ComPtr<ID2D1DeviceContext> ctx;
	ThrowIfFailed(CompositionDeviceManager::GetD2DDevice()->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_ENABLE_MULTITHREADED_OPTIMIZATIONS, &ctx));
	ThrowIfFailed(ctx.As(&m_d2dContext));
	m_fontManager = new CustomFontManager(m_dwriteFactory);
	_Current = this;
}

NativeInterop::~NativeInterop()
{
	delete m_fontManager;
	m_fontManager = nullptr;
	if (_Current == this)
		_Current = nullptr;
}

IAsyncAction^ NativeInterop::ListenForFontSetExpirationAsync()
{
	return create_async([this]
		{
			if (m_systemFontSet != nullptr)
			{
				auto handle = m_systemFontSet->GetExpirationEvent();
				WaitForSingleObject(handle, INFINITE);

				m_isFontSetStale = true;
				FontSetInvalidated(this, nullptr);
			}
		});
}

DWriteFontSet^ NativeInterop::GetFonts(Uri^ uri)
{
	return DirectWrite::GetFonts(uri, m_dwriteFactory);
}

IVectorView<DWriteFontSet^>^ NativeInterop::GetFonts(IVectorView<Uri^>^ uris)
{
	return DirectWrite::GetFonts(uris, m_dwriteFactory);
}

DWriteFontSet^ NativeInterop::GetSystemFonts()
{
	if (m_isFontSetStale)
	{
		m_systemFontSet = nullptr;
		m_appFontSet = nullptr;
	}

	if (m_systemFontSet == nullptr || m_appFontSet == nullptr)
	{
		ComPtr<IDWriteFontSet1> fontSet;
		ComPtr<IDWriteFontCollection3> fontCollection;

		ThrowIfFailed(m_dwriteFactory->GetSystemFontCollection(true, DWRITE_FONT_FAMILY_MODEL_WEIGHT_STRETCH_STYLE, &fontCollection));
		ThrowIfFailed(fontCollection->GetFontSet(&fontSet));
		m_fontCollection = fontCollection;

		ComPtr<IDWriteFontSet3> fontSet3;
		ThrowIfFailed(fontSet.As(&fontSet3));
		m_systemFontSet = fontSet3;

        m_appFontSet = DirectWrite::GetFonts(fontCollection);
		m_isFontSetStale = false;

		// We listen for the expiration event on a background thread
		// with an infinite thread block, so don't await this.
		ListenForFontSetExpirationAsync();
	}

	return m_appFontSet;
}

IVectorView<DWriteFontSet^>^ NativeInterop::GetFonts(IVectorView<StorageFile^>^ files)
{
	Vector<DWriteFontSet^>^ fontSets = ref new Vector<DWriteFontSet^>();

	for (StorageFile^ file : files)
	{
		fontSets->Append(GetFonts(file));
	}

	return fontSets->GetView();
}

DWriteFontSet^ NativeInterop::GetFonts(Platform::String^ filePath)
{
	if (filePath == nullptr || filePath->IsEmpty())
		return nullptr;

	try
	{
		ComPtr<IDWriteFontFile> fontFile;
		HRESULT hr = m_dwriteFactory->CreateFontFileReference(filePath->Data(), nullptr, &fontFile);
		if (FAILED(hr))
			return nullptr;

		BOOL isSupported = FALSE;
		DWRITE_FONT_FILE_TYPE fileType;
		DWRITE_FONT_FACE_TYPE faceType;
		UINT32 numberOfFaces = 0;
		hr = fontFile->Analyze(&isSupported, &fileType, &faceType, &numberOfFaces);
		if (FAILED(hr) || !isSupported || numberOfFaces == 0)
			return nullptr;

		ComPtr<IDWriteFontSetBuilder1> builder;
		hr = m_dwriteFactory->CreateFontSetBuilder(&builder);
		if (FAILED(hr))
			return nullptr;

		for (UINT32 i = 0; i < numberOfFaces; ++i)
		{
			ComPtr<IDWriteFontFaceReference> faceRef;
			if (SUCCEEDED(m_dwriteFactory->CreateFontFaceReference(fontFile.Get(), i, DWRITE_FONT_SIMULATIONS_NONE, &faceRef)))
				builder->AddFontFaceReference(faceRef.Get());
		}

		ComPtr<IDWriteFontSet> fontSet;
		hr = builder->CreateFontSet(&fontSet);
		if (FAILED(hr))
			return nullptr;

		ComPtr<IDWriteFontCollection1> collection1;
		hr = m_dwriteFactory->CreateFontCollectionFromFontSet(fontSet.Get(), &collection1);
		if (FAILED(hr))
			return nullptr;

		ComPtr<IDWriteFontCollection3> collection3;
		if (FAILED(collection1.As<IDWriteFontCollection3>(&collection3)) || !collection3)
			return nullptr;

		return DirectWrite::GetFonts(collection3)->Inflate();
	}
	catch (...)
	{
		return nullptr;
	}
}

DWriteFontSet^ NativeInterop::GetFonts(StorageFile^ file)
{
	if (file == nullptr)
		return nullptr;

	return GetFonts(file->Path);
}

DWriteFallbackFont^ NativeInterop::CreateEmptyFallback()
{
	ComPtr<IDWriteFontFallbackBuilder> builder;
	m_dwriteFactory->CreateFontFallbackBuilder(&builder);

	ComPtr<IDWriteFontFallback> fallback;
	builder->CreateFontFallback(&fallback);

	return ref new DWriteFallbackFont(fallback);
}

Platform::String^ NativeInterop::GetPathData(DWriteFontFace^ fontFace, UINT16 glyphIndicie)
{
	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();

	uint16 indicies[1];
	indicies[0] = glyphIndicie;

	ComPtr<ID2D1PathGeometry> geom;
	m_d2dFactory->CreatePathGeometry(&geom);

	ComPtr<ID2D1GeometrySink> geometrySink;
	geom->Open(&geometrySink);
	
	face->GetGlyphRunOutline(
		64,
		indicies,
		nullptr,
		nullptr,
		ARRAYSIZE(indicies),
		false,
		false,
		geometrySink.Get());

	geometrySink->Close();

	ComPtr<SVGGeometrySink> sink = new (std::nothrow) SVGGeometrySink();
	geom->Stream(sink.Get());
	sink->Close();

	//delete[] indicies;
	return sink->GetPathData();
}

PathData^ NativeInterop::GetGlyphPath(DWriteFontFace^ fontFace, UINT16 glyphIndex, float fontSize)
{
	if (fontFace == nullptr)
		return ref new PathData(ref new String(), Rect::Empty);

	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();
	if (face == nullptr)
		return ref new PathData(ref new String(), Rect::Empty);

	uint16 indicies[1] = { glyphIndex };

	ComPtr<ID2D1PathGeometry> geom;
	m_d2dFactory->CreatePathGeometry(&geom);

	ComPtr<ID2D1GeometrySink> geometrySink;
	geom->Open(&geometrySink);

	face->GetGlyphRunOutline(
		fontSize > 0.0f ? fontSize : 512.0f,
		indicies,
		nullptr,
		nullptr,
		1,
		false,
		false,
		geometrySink.Get());

	geometrySink->Close();

	ComPtr<SVGGeometrySink> sink = new (std::nothrow) SVGGeometrySink();
	geom->Stream(sink.Get());

	D2D1_RECT_F bounds{};
	geom->GetBounds(D2D1::Matrix3x2F::Identity(), &bounds);

	PathData^ data = nullptr;
	if (isinf(bounds.left) || isinf(bounds.top) || isnan(bounds.left) || isnan(bounds.top))
	{
		data = ref new PathData(ref new String(), Rect::Empty);
	}
	else
	{
		data = ref new PathData(sink->GetPathData(), Rect(bounds.left, bounds.top, bounds.right - bounds.left, bounds.bottom - bounds.top));
	}

	sink->Close();
	return data;
}

PathData^ NativeInterop::GetTextPath(DWriteFontFace^ fontFace, Platform::String^ text, float fontSize, DWriteTypographyFeatureName feature)
{
	if (feature == DWriteTypographyFeatureName::None)
		return GetTextPath(fontFace, text, fontSize, static_cast<DWriteTypographyCollection^>(nullptr));

	auto col = ref new DWriteTypographyCollection(feature, 1);
	return GetTextPath(fontFace, text, fontSize, col);
}

PathData^ NativeInterop::GetTextPath(DWriteFontFace^ fontFace, Platform::String^ text, float fontSize, DWriteTypographyCollection^ typography)
{
	if (fontFace == nullptr || text == nullptr || text->Length() == 0)
		return ref new PathData(ref new String(), Rect::Empty);

	INT32 glyphIdx = -1;
	if (typography != nullptr && typography->FeatureCount > 0)
	{
		glyphIdx = GetTypographicGlyph(fontFace, text, typography);
	}

	if (glyphIdx <= 0)
	{
		glyphIdx = fontFace->GetGlyphIndice(text->Data()[0]);
	}

	if (glyphIdx >= 0)
	{
		return GetGlyphPath(fontFace, static_cast<UINT16>(glyphIdx), fontSize);
	}

	return ref new PathData(ref new String(), Rect::Empty);
}

IVectorView<PathData^>^ NativeInterop::GetPathDatas(DWriteFontFace^ fontFace, const Platform::Array<UINT16>^ glyphIndicies)
{
	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();
	Vector<PathData^>^ paths = ref new Vector<PathData^>();

	for (int i = 0; i < glyphIndicies->Length; i++)
	{
		auto ind = glyphIndicies[i];
		if (ind == 0)
			continue;

		uint16 indicies[1];
		indicies[0] = ind;

		ComPtr<ID2D1PathGeometry> geom;
		m_d2dFactory->CreatePathGeometry(&geom);

		ComPtr<ID2D1GeometrySink> geometrySink;
		geom->Open(&geometrySink);

		face->GetGlyphRunOutline(
			256,
			indicies,
			nullptr,
			nullptr,
			ARRAYSIZE(indicies),
			false,
			false,
			geometrySink.Get());

		geometrySink->Close();

		ComPtr<SVGGeometrySink> sink = new (std::nothrow) SVGGeometrySink();
		geom->Stream(sink.Get());

		D2D1_RECT_F bounds;
		geom->GetBounds(D2D1_MATRIX_3X2_F { 1, 0, 0, 1, 0, 0 }, &bounds);
		
		if (isinf(bounds.left) || isinf(bounds.top))
		{
			paths->Append(
				ref new PathData(ref new String(), Rect::Empty));
		}
		else
		{
			paths->Append(
				ref new PathData(sink->GetPathData(), Rect(bounds.left, bounds.top, bounds.right - bounds.left, bounds.bottom - bounds.top)));
		}

		sink->Close();

		//delete[] indicies;
		sink = nullptr;
		geometrySink = nullptr;
		geom = nullptr;
	}

	return paths->GetView();
}

DWriteTextLayoutAnalysis^ NativeInterop::AnalyzeCharacterLayout(DWriteTextLayoutDefinition^ layoutDef)
{
	if (layoutDef == nullptr || layoutDef->Text == nullptr || layoutDef->Text->Length() == 0)
		return nullptr;

	float width = layoutDef->RequestedWidth > 0.0f ? layoutDef->RequestedWidth : 1000.0f;
	float height = layoutDef->RequestedHeight > 0.0f ? layoutDef->RequestedHeight : 1000.0f;
	float fontSize = layoutDef->FontSize > 0.0f ? layoutDef->FontSize : 64.0f;

	ComPtr<IDWriteTextFormat3> textFormat;
	ComPtr<IDWriteFontCollection> fontCollection;
	Platform::String^ familyName = nullptr;

	if (layoutDef->FontFace != nullptr)
	{
		familyName = layoutDef->FontFace->Properties->FamilyName;
		auto col3 = layoutDef->FontFace->GetFontCollection();
		if (col3 != nullptr)
			fontCollection = col3;

		textFormat = CreateIDWriteTextFormat(
			layoutDef->FontFace,
			layoutDef->FontFace->Properties->Weight,
			layoutDef->FontFace->Properties->Style,
			layoutDef->FontFace->Properties->Stretch,
			fontSize);
	}

	//if (textFormat == nullptr)
	//{
	//	ComPtr<IDWriteTextFormat> tempFormat;
	//	HRESULT hr = m_dwriteFactory->CreateTextFormat(
	//		familyName->Data(),
	//		fontCollection.Get(),
	//		static_cast<DWRITE_FONT_WEIGHT>(layoutDef->FontWeight.Weight),
	//		static_cast<DWRITE_FONT_STYLE>(layoutDef->FontStyle),
	//		static_cast<DWRITE_FONT_STRETCH>(layoutDef->FontStretch),
	//		fontSize,
	//		L"en-us",
	//		&tempFormat);

	//	if (FAILED(hr))
	//		return nullptr;

	//	tempFormat.As(&textFormat);
	//}

	if (textFormat == nullptr)
		return nullptr;

	ComPtr<IDWriteTextLayout> textLayout;
	HRESULT hr = m_dwriteFactory->CreateTextLayout(
		layoutDef->Text->Data(),
		layoutDef->Text->Length(),
		textFormat.Get(),
		width,
		height,
		&textLayout);

	if (FAILED(hr))
		return nullptr;

	if (fontCollection != nullptr)
	{
		textLayout->SetFontCollection(fontCollection.Get(), DWRITE_TEXT_RANGE{ 0, layoutDef->Text->Length() });
		textLayout->SetFontFamilyName(familyName->Data(), DWRITE_TEXT_RANGE{ 0, layoutDef->Text->Length() });
	}

	if (layoutDef->Typography != nullptr && layoutDef->Typography->FeatureCount > 0)
	{
		ComPtr<IDWriteTypography> typo = layoutDef->Typography->GetDWriteTypography();
		if (typo != nullptr)
		{
			textLayout->SetTypography(typo.Get(), DWRITE_TEXT_RANGE{ 0, layoutDef->Text->Length() });
		}
	}

	ComPtr<ColorTextAnalyzer> ana = new (std::nothrow) ColorTextAnalyzer(m_d2dFactory, m_dwriteFactory, m_d2dContext);
	ana->IsCharacterAnalysisMode = true;
	ana->EnableColorFonts = layoutDef->EnableColorFonts;
	textLayout->Draw(m_d2dContext.Get(), ana.Get(), 0, 0);

	DWriteTextLayoutAnalysis^ analysis = ref new DWriteTextLayoutAnalysis(ana, nullptr);
	ana = nullptr;
	return analysis;
}

DWriteTextLayoutAnalysis^ NativeInterop::AnalyzeGlyphLayout(DWriteFontFace^ fontFace, UINT16 glyphIndex)
{
	ComPtr<IDWriteFontFace3> face = fontFace->GetFontFace();

	ComPtr<ColorTextAnalyzer> ana = new (std::nothrow) ColorTextAnalyzer(m_d2dFactory, m_dwriteFactory, m_d2dContext);
	ana->IsCharacterAnalysisMode = true;

	DWRITE_GLYPH_RUN glyphRun = {};
	glyphRun.fontFace = face.Get();
	glyphRun.fontEmSize = 64;
	glyphRun.glyphCount = 1;

	UINT16 indices[1] = { glyphIndex };
	glyphRun.glyphIndices = indices;

	FLOAT advances[1] = { 0 };
	glyphRun.glyphAdvances = advances;

	ana->DrawGlyphRun(nullptr, 0, 0, DWRITE_MEASURING_MODE_NATURAL, &glyphRun, nullptr, nullptr);

	DWriteTextLayoutAnalysis^ analysis = ref new DWriteTextLayoutAnalysis(ana, nullptr);

	ana = nullptr;
	return analysis;
}

DWriteTextLayoutAnalysis^ NativeInterop::AnalyzeCharacter(DWriteFontFace^ fontFace, Platform::String^ text, DWriteTypographyFeatureName feature)
{
	if (feature == DWriteTypographyFeatureName::None)
		return AnalyzeCharacter(fontFace, text, static_cast<DWriteTypographyCollection^>(nullptr));

	auto col = ref new DWriteTypographyCollection(feature, 1);
	return AnalyzeCharacter(fontFace, text, col);
}

DWriteTextLayoutAnalysis^ NativeInterop::AnalyzeCharacter(DWriteFontFace^ fontFace, Platform::String^ text, DWriteTypographyCollection^ typography)
{
	if (fontFace == nullptr || text == nullptr || text->Length() == 0)
		return nullptr;

	FontWeight weight;
	weight.Weight = fontFace->Properties->Weight.Weight;
	FontStyle style = fontFace->Properties->Style;
	FontStretch stretch = fontFace->Properties->Stretch;
	ComPtr<IDWriteTextFormat3> idFormat = CreateIDWriteTextFormat(fontFace, weight, style, stretch, 64.0f);

	ComPtr<IDWriteTextLayout> textLayout;
	HRESULT hr = m_dwriteFactory->CreateTextLayout(
		text->Data(),
		text->Length(),
		idFormat.Get(),
		1000.0f,
		1000.0f,
		&textLayout);

	if (FAILED(hr))
		return nullptr;

	if (typography != nullptr && typography->FeatureCount > 0)
	{
		ComPtr<IDWriteTypography> dwriteTypo = typography->GetDWriteTypography();
		if (dwriteTypo != nullptr)
			textLayout->SetTypography(dwriteTypo.Get(), DWRITE_TEXT_RANGE{ 0, text->Length() });
	}

	ComPtr<ColorTextAnalyzer> ana = new (std::nothrow) ColorTextAnalyzer(m_d2dFactory, m_dwriteFactory, m_d2dContext);
	ana->IsCharacterAnalysisMode = true;
	textLayout->Draw(m_d2dContext.Get(), ana.Get(), 0, 0);

	DWriteTextLayoutAnalysis^ analysis = ref new DWriteTextLayoutAnalysis(ana, nullptr);
	ana = nullptr;
	return analysis;
}

byte* GetPointerToPixelData(IBuffer^ pixelBuffer, unsigned int* length)
{
	if (length != nullptr)
	{
		*length = pixelBuffer->Length;
	}
	// Query the IBufferByteAccess interface.  
	Microsoft::WRL::ComPtr<IBufferByteAccess> bufferByteAccess;
	reinterpret_cast<IInspectable*>(pixelBuffer)->QueryInterface(IID_PPV_ARGS(&bufferByteAccess));

	// Retrieve the buffer data.  
	byte* pixels = nullptr;
	bufferByteAccess->Buffer(&pixels);
	return pixels;
}

IAsyncOperation<bool>^ NativeInterop::UnpackWOFFAsync(IBuffer^ buffer, IOutputStream^ stream)
{
	// 1. Unpack the WOFF / WOFF2 data
	unsigned int length = 0;
	auto bytes = GetPointerToPixelData(buffer, &length);
	if (bytes == nullptr || length == 0)
		return create_async([] { return task_from_result(false); });

	ComPtr<IDWriteFactory7> factory = m_fontManager->GetIsolatedFactory();
	DWRITE_CONTAINER_TYPE containerType = factory->AnalyzeContainerType(bytes, length);
	if (containerType != DWRITE_CONTAINER_TYPE_WOFF && containerType != DWRITE_CONTAINER_TYPE_WOFF2)
		return create_async([] { return task_from_result(false); });

	ComPtr<IDWriteFontFileStream> fileStream;
	auto result = factory->UnpackFontFile(containerType, bytes, length, &fileStream);

	if (result != S_OK || fileStream == nullptr)
		return create_async([] { return task_from_result(false); });
	else
		return DirectWrite::SaveFontStreamAsync(fileStream, stream);
}

ComPtr<IDWriteTextFormat3> CharacterMapCX::NativeInterop::CreateIDWriteTextFormat(DWriteFontFace^ fontFace, FontWeight weight, FontStyle style, FontStretch stretch, float fontSize)
{
	ComPtr<IDWriteTextFormat> tempFormat;
	m_dwriteFactory->CreateTextFormat(
		fontFace->Properties->FamilyName->Data(),
		fontFace->GetFontCollection().Get(),
		static_cast<DWRITE_FONT_WEIGHT>(weight.Weight),
		static_cast<DWRITE_FONT_STYLE>(style),
		static_cast<DWRITE_FONT_STRETCH>(stretch),
		fontSize,
		L"en-us",
		&tempFormat);

	tempFormat->SetFlowDirection(DWRITE_FLOW_DIRECTION_TOP_TO_BOTTOM);
	tempFormat->SetReadingDirection(DWRITE_READING_DIRECTION_LEFT_TO_RIGHT);

	ComPtr<IDWriteTextFormat3> idFormat;
	ThrowIfFailed(tempFormat.As(&idFormat));
	return idFormat;
}

class GlyphCollector : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IDWriteTextRenderer, IDWritePixelSnapping>
{
public:
	INT32 GlyphIndex = -1;

	GlyphCollector() { }

	IFACEMETHOD(IsPixelSnappingDisabled)(_In_opt_ void* clientDrawingContext, _Out_ BOOL* isDisabled) override
	{
		*isDisabled = FALSE;
		return S_OK;
	}

	IFACEMETHOD(GetCurrentTransform)(_In_opt_ void* clientDrawingContext, _Out_ DWRITE_MATRIX* transform) override
	{
		transform->m11 = 1.0f; transform->m12 = 0.0f;
		transform->m21 = 0.0f; transform->m22 = 1.0f;
		transform->dx = 0.0f; transform->dy = 0.0f;
		return S_OK;
	}

	IFACEMETHOD(GetPixelsPerDip)(_In_opt_ void* clientDrawingContext, _Out_ FLOAT* pixelsPerDip) override
	{
		*pixelsPerDip = 1.0f;
		return S_OK;
	}

	IFACEMETHOD(DrawGlyphRun)(
		_In_opt_ void* clientDrawingContext,
		FLOAT baselineOriginX,
		FLOAT baselineOriginY,
		DWRITE_MEASURING_MODE measuringMode,
		_In_ DWRITE_GLYPH_RUN const* glyphRun,
		_In_ DWRITE_GLYPH_RUN_DESCRIPTION const* glyphRunDescription,
		IUnknown* clientDrawingEffect) override
	{
		if (glyphRun != nullptr && glyphRun->glyphCount > 0)
		{
			GlyphIndex = glyphRun->glyphIndices[0];
		}
		return S_OK;
	}

	IFACEMETHOD(DrawUnderline)(_In_opt_ void*, FLOAT, FLOAT, _In_ DWRITE_UNDERLINE const*, IUnknown*) override { return S_OK; }
	IFACEMETHOD(DrawStrikethrough)(_In_opt_ void*, FLOAT, FLOAT, _In_ DWRITE_STRIKETHROUGH const*, IUnknown*) override { return S_OK; }
	IFACEMETHOD(DrawInlineObject)(_In_opt_ void*, FLOAT, FLOAT, IDWriteInlineObject*, BOOL, BOOL, IUnknown*) override { return S_OK; }
};

INT32 CharacterMapCX::NativeInterop::GetTypographicGlyph(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	DWriteTypographyFeatureName feature)
{
	if (feature == DWriteTypographyFeatureName::None)
		return GetTypographicGlyph(fontFace, text, static_cast<DWriteTypographyCollection^>(nullptr));

	auto col = ref new DWriteTypographyCollection(feature, 1);
	return GetTypographicGlyph(fontFace, text, col);
}

INT32 CharacterMapCX::NativeInterop::GetTypographicGlyph(
	DWriteFontFace^ fontFace,
	Platform::String^ text,
	DWriteTypographyCollection^ typography)
{
	if (fontFace == nullptr || text == nullptr || text->Length() == 0)
		return -1;

	FontWeight weight;
	weight.Weight = fontFace->Properties->Weight.Weight;
	FontStyle style = fontFace->Properties->Style;
	FontStretch stretch = fontFace->Properties->Stretch;
	ComPtr<IDWriteTextFormat3> idFormat = CreateIDWriteTextFormat(fontFace, weight, style, stretch, 24.0f);

	ComPtr<IDWriteTextLayout> textLayout;
	HRESULT hr = m_dwriteFactory->CreateTextLayout(
		text->Data(),
		text->Length(),
		idFormat.Get(),
		1000.0f,
		1000.0f,
		&textLayout);

	if (FAILED(hr))
		return -1;

	if (typography != nullptr && typography->FeatureCount > 0)
	{
		ComPtr<IDWriteTypography> dwriteTypo = typography->GetDWriteTypography();
		if (dwriteTypo != nullptr)
			textLayout->SetTypography(dwriteTypo.Get(), DWRITE_TEXT_RANGE{ 0, text->Length() });
	}

	auto collector = Make<GlyphCollector>();
	hr = textLayout->Draw(nullptr, collector.Get(), 0, 0);

	if (SUCCEEDED(hr))
		return collector->GlyphIndex;

	return -1;
}

namespace
{
	constexpr int kGwlpWndProc = -4;
	constexpr UINT kWmNull = 0x0000;

	MIDL_INTERFACE("45D64A29-A63E-4CB6-B498-5781D298CB4F")
	ICoreWindowInteropLocal : public IUnknown
	{
	public:
		virtual HRESULT STDMETHODCALLTYPE get_WindowHandle(HWND* hwnd) = 0;
		virtual HRESULT STDMETHODCALLTYPE put_MessageHandled(boolean value) = 0;
	};

	typedef LRESULT(WINAPI* PFN_WndProc)(HWND, UINT, WPARAM, LPARAM);
#ifdef _WIN64
	typedef LONG_PTR(WINAPI* PFN_SetWindowLongPtr)(HWND, int, LONG_PTR);
	constexpr const char* kSetWindowLongProcName = "SetWindowLongPtrW";
#else
	typedef LONG(WINAPI* PFN_SetWindowLongPtr)(HWND, int, LONG);
	constexpr const char* kSetWindowLongProcName = "SetWindowLongW";
#endif
	typedef LRESULT(WINAPI* PFN_CallWindowProcW)(PFN_WndProc, HWND, UINT, WPARAM, LPARAM);

	std::once_flag s_user32Once;
	PFN_SetWindowLongPtr s_pfnSetWindowLongPtr = nullptr;
	PFN_CallWindowProcW s_pfnCallWindowProc = nullptr;

	thread_local PFN_WndProc t_prevWndProc = nullptr;
	thread_local int t_nestingDepth = 0;

	LRESULT CALLBACK CoreWindowCleanupWndProc(HWND hWnd, UINT msg, WPARAM wParam, LPARAM lParam)
	{
		PFN_WndProc prev = t_prevWndProc;
		if (prev == nullptr || s_pfnCallWindowProc == nullptr)
			return 0;

		t_nestingDepth++;
		LRESULT result = s_pfnCallWindowProc(prev, hWnd, msg, wParam, lParam);
		t_nestingDepth--;

		if (t_nestingDepth == 0 && t_prevWndProc != nullptr)
			s_pfnCallWindowProc(t_prevWndProc, hWnd, kWmNull, 0, 0);

		return result;
	}
}

// Workaround for Windowing bug noted in
// https://github.com/microsoft/microsoft-ui-xaml/issues/12384
void CharacterMapCX::NativeInterop::PrepareCoreWindowForClose(Windows::UI::Core::CoreWindow^ coreWindow)
{
	if (coreWindow == nullptr)
		return;

	std::call_once(s_user32Once, []()
	{
		if (HMODULE user32 = GetModuleHandleW(L"user32.dll"))
		{
			s_pfnSetWindowLongPtr = reinterpret_cast<PFN_SetWindowLongPtr>(
				GetProcAddress(user32, kSetWindowLongProcName));
			s_pfnCallWindowProc = reinterpret_cast<PFN_CallWindowProcW>(
				GetProcAddress(user32, "CallWindowProcW"));
		}
	});

	if (s_pfnSetWindowLongPtr == nullptr || s_pfnCallWindowProc == nullptr)
		return;

	ComPtr<IInspectable> inspectable(reinterpret_cast<IInspectable*>(coreWindow));
	ComPtr<ICoreWindowInteropLocal> interop;
	if (FAILED(inspectable.As(&interop)) || interop == nullptr)
		return;

	HWND hwnd = nullptr;
	if (FAILED(interop->get_WindowHandle(&hwnd)) || hwnd == nullptr)
		return;

	t_nestingDepth = 0;
	t_prevWndProc = reinterpret_cast<PFN_WndProc>(
		s_pfnSetWindowLongPtr(hwnd, kGwlpWndProc, reinterpret_cast<LONG_PTR>(&CoreWindowCleanupWndProc)));
}
