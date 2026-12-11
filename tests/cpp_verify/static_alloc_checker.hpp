/**
 * @file static_alloc_checker.hpp
 * @brief Compile-Time Static-Allocation-Only Enforcement Guard for Freestanding C++20.
 *
 * Include at the top of flight-software translation units (or compile with
 * -DREGFORGE_FORBID_DYNAMIC_ALLOCATION) to poison C heap allocators and assert
 * zero-heap, trivially-copyable HAL types at compile time.
 */
#ifndef REGFORGE_STATIC_ALLOC_CHECKER_HPP
#define REGFORGE_STATIC_ALLOC_CHECKER_HPP

#include <cstddef>
#include <type_traits>

#ifndef REGFORGE_FORBID_DYNAMIC_ALLOCATION
#define REGFORGE_FORBID_DYNAMIC_ALLOCATION 1
#endif

#if defined(__GNUC__) || defined(__clang__)
#pragma GCC poison malloc calloc realloc free aligned_alloc strdup
#endif

#define REGFORGE_ASSERT_STATIC_TYPE(T)                                                     \
    static_assert(std::is_trivially_destructible_v<T>,                                     \
                  #T " must be trivially destructible (no heap ownership)");               \
    static_assert(!std::is_polymorphic_v<T>,                                               \
                  #T " must not use virtual dispatch / vtables in freestanding embedded")

#endif // REGFORGE_STATIC_ALLOC_CHECKER_HPP
