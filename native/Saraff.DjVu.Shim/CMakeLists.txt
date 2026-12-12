cmake_minimum_required(VERSION 3.20)

project(Saraff.DjVu.Shim LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

option(SARAFF_DJVU_WITH_DJVULIBRE "Link the shim against DjVuLibre" OFF)
option(SARAFF_DJVU_NAMESPACES "DjVuLibre was built with C++ namespaces" ON)

add_library(saraff_djvu_shim SHARED
    src/shim_stub.cpp
    src/shim_encode_jb2.cpp
    src/shim_encode_iw44.cpp
    src/shim_encode_palette.cpp
    src/shim_write_text.cpp
    src/shim_write_metadata.cpp
    src/shim_write_outline.cpp
    src/shim_write_dirm.cpp
    src/shim_write_annotation_text.cpp
)

target_include_directories(saraff_djvu_shim PUBLIC
    ${CMAKE_CURRENT_SOURCE_DIR}/include
)

set_target_properties(saraff_djvu_shim PROPERTIES
    OUTPUT_NAME saraff_djvu_shim
    CXX_VISIBILITY_PRESET hidden
    VISIBILITY_INLINES_HIDDEN YES
)

if(SARAFF_DJVU_WITH_DJVULIBRE)
    find_path(DJVULIBRE_INCLUDE_DIR libdjvu/JB2Image.h)
    find_library(DJVULIBRE_LIBRARY NAMES djvulibre libdjvulibre)
    if(NOT DJVULIBRE_INCLUDE_DIR OR NOT DJVULIBRE_LIBRARY)
        message(FATAL_ERROR "DjVuLibre was requested but was not found.")
    endif()
    target_include_directories(saraff_djvu_shim PRIVATE ${DJVULIBRE_INCLUDE_DIR})
    find_package(Threads REQUIRED)
    target_link_libraries(saraff_djvu_shim PRIVATE ${DJVULIBRE_LIBRARY} Threads::Threads)
    target_compile_definitions(saraff_djvu_shim PRIVATE
        SARAFF_DJVU_WITH_DJVULIBRE=1
    )
    if(SARAFF_DJVU_NAMESPACES)
        target_compile_definitions(saraff_djvu_shim PRIVATE HAVE_NAMESPACES=1)
    endif()
endif()

if(WIN32)
    target_compile_definitions(saraff_djvu_shim PRIVATE SARAFF_DJVU_SHIM_EXPORTS=1)
endif()
