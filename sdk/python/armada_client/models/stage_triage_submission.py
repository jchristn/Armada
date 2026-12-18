from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.stage_triage_duplicate import StageTriageDuplicate
    from ..models.stage_triage_routing import StageTriageRouting


T = TypeVar("T", bound="StageTriageSubmission")

_WIRE_NAMES = camel_names(
    "classification",
    "priority",
    "duplicates",
    "routing",
    "summary",
)


@_attrs_define
class StageTriageSubmission:
    """
    Attributes:
        classification (str):
        priority (str):
        duplicates (list[StageTriageDuplicate]):
        routing (StageTriageRouting):
        summary (str):
    """

    classification: str
    priority: str
    duplicates: list[StageTriageDuplicate]
    routing: StageTriageRouting
    summary: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        classification = self.classification

        priority = self.priority

        duplicates = []
        for duplicates_item_data in self.duplicates:
            duplicates_item = duplicates_item_data.to_dict()
            duplicates.append(duplicates_item)

        routing = self.routing.to_dict()

        summary = self.summary

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "classification": classification,
                "priority": priority,
                "duplicates": duplicates,
                "routing": routing,
                "summary": summary,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_triage_duplicate import StageTriageDuplicate  # noqa: PLC0415
        from ..models.stage_triage_routing import StageTriageRouting  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        classification = d.pop("classification")

        priority = d.pop("priority")

        duplicates = []
        _duplicates = d.pop("duplicates")
        for duplicates_item_data in _duplicates:
            duplicates_item = StageTriageDuplicate.from_dict(duplicates_item_data)

            duplicates.append(duplicates_item)

        routing = StageTriageRouting.from_dict(d.pop("routing"))

        summary = d.pop("summary")

        stage_triage_submission = cls(
            classification=classification,
            priority=priority,
            duplicates=duplicates,
            routing=routing,
            summary=summary,
        )

        stage_triage_submission.additional_properties = d
        return stage_triage_submission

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
