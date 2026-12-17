from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.usage_coverage import UsageCoverage
    from ..models.usage_mission_row import UsageMissionRow
    from ..models.usage_pricing_attribution import UsagePricingAttribution


T = TypeVar("T", bound="UsageMissionResult")

_WIRE_NAMES = camel_names(
    "Coverage",
    "Success",
    "TotalRecords",
    "Objects",
    "TotalMs",
    "Pricing",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class UsageMissionResult:
    """
    Attributes:
        coverage (UsageCoverage):
        success (bool):
        total_records (int):
        objects (list[UsageMissionRow]):
        total_ms (float):
        pricing (None | Unset | UsagePricingAttribution):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    coverage: UsageCoverage
    success: bool
    total_records: int
    objects: list[UsageMissionRow]
    total_ms: float
    pricing: None | Unset | UsagePricingAttribution = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415

        coverage = self.coverage.to_dict()

        success = self.success

        total_records = self.total_records

        objects = []
        for objects_item_data in self.objects:
            objects_item = objects_item_data.to_dict()
            objects.append(objects_item)

        total_ms = self.total_ms

        pricing: dict[str, Any] | None | Unset
        if isinstance(self.pricing, Unset):
            pricing = UNSET
        elif isinstance(self.pricing, UsagePricingAttribution):
            pricing = self.pricing.to_dict()
        else:
            pricing = self.pricing

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Coverage": coverage,
                "Success": success,
                "TotalRecords": total_records,
                "Objects": objects,
                "TotalMs": total_ms,
            }
        )
        if pricing is not UNSET:
            field_dict["Pricing"] = pricing
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_coverage import UsageCoverage  # noqa: PLC0415
        from ..models.usage_mission_row import UsageMissionRow  # noqa: PLC0415
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        coverage = UsageCoverage.from_dict(d.pop("Coverage"))

        success = d.pop("Success")

        total_records = d.pop("TotalRecords")

        objects = []
        _objects = d.pop("Objects")
        for objects_item_data in _objects:
            objects_item = UsageMissionRow.from_dict(objects_item_data)

            objects.append(objects_item)

        total_ms = d.pop("TotalMs")

        def _parse_pricing(data: object) -> None | Unset | UsagePricingAttribution:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                pricing_type_0 = UsagePricingAttribution.from_dict(data)

                return pricing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsagePricingAttribution, data)

        pricing = _parse_pricing(d.pop("Pricing", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        usage_mission_result = cls(
            coverage=coverage,
            success=success,
            total_records=total_records,
            objects=objects,
            total_ms=total_ms,
            pricing=pricing,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        usage_mission_result.additional_properties = d
        return usage_mission_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
