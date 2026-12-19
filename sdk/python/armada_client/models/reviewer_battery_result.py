from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.reviewer_battery_run import ReviewerBatteryRun


T = TypeVar("T", bound="ReviewerBatteryResult")

_WIRE_NAMES = camel_names(
    "Preview",
    "ReviewsPerRun",
    "Runs",
)


@_attrs_define
class ReviewerBatteryResult:
    """
    Attributes:
        preview (bool):
        reviews_per_run (int):
        runs (list[ReviewerBatteryRun]):
    """

    preview: bool
    reviews_per_run: int
    runs: list[ReviewerBatteryRun]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        preview = self.preview

        reviews_per_run = self.reviews_per_run

        runs = []
        for runs_item_data in self.runs:
            runs_item = runs_item_data.to_dict()
            runs.append(runs_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Preview": preview,
                "ReviewsPerRun": reviews_per_run,
                "Runs": runs,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.reviewer_battery_run import ReviewerBatteryRun  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        preview = d.pop("Preview")

        reviews_per_run = d.pop("ReviewsPerRun")

        runs = []
        _runs = d.pop("Runs")
        for runs_item_data in _runs:
            runs_item = ReviewerBatteryRun.from_dict(runs_item_data)

            runs.append(runs_item)

        reviewer_battery_result = cls(
            preview=preview,
            reviews_per_run=reviews_per_run,
            runs=runs,
        )

        reviewer_battery_result.additional_properties = d
        return reviewer_battery_result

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
