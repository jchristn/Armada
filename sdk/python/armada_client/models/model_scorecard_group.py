from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_scorecard_metric import ModelScorecardMetric


T = TypeVar("T", bound="ModelScorecardGroup")

_WIRE_NAMES = camel_names(
    "RevisionIds",
    "Pooled",
    "Missions",
    "Attempts",
    "Metrics",
    "Note",
)


@_attrs_define
class ModelScorecardGroup:
    """
    Attributes:
        revision_ids (list[str]):
        pooled (bool):
        missions (int):
        attempts (int):
        metrics (list[ModelScorecardMetric]):
        note (None | str | Unset):
    """

    revision_ids: list[str]
    pooled: bool
    missions: int
    attempts: int
    metrics: list[ModelScorecardMetric]
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        revision_ids = self.revision_ids

        pooled = self.pooled

        missions = self.missions

        attempts = self.attempts

        metrics = []
        for metrics_item_data in self.metrics:
            metrics_item = metrics_item_data.to_dict()
            metrics.append(metrics_item)

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RevisionIds": revision_ids,
                "Pooled": pooled,
                "Missions": missions,
                "Attempts": attempts,
                "Metrics": metrics,
            }
        )
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_scorecard_metric import ModelScorecardMetric  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        revision_ids = cast(list[str], d.pop("RevisionIds"))

        pooled = d.pop("Pooled")

        missions = d.pop("Missions")

        attempts = d.pop("Attempts")

        metrics = []
        _metrics = d.pop("Metrics")
        for metrics_item_data in _metrics:
            metrics_item = ModelScorecardMetric.from_dict(metrics_item_data)

            metrics.append(metrics_item)

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        model_scorecard_group = cls(
            revision_ids=revision_ids,
            pooled=pooled,
            missions=missions,
            attempts=attempts,
            metrics=metrics,
            note=note,
        )

        model_scorecard_group.additional_properties = d
        return model_scorecard_group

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
