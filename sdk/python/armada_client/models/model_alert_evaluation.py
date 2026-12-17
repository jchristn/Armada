from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_alert import ModelAlert
    from ..models.model_alert_target import ModelAlertTarget


T = TypeVar("T", bound="ModelAlertEvaluation")

_WIRE_NAMES = camel_names(
    "EvaluatedUtc",
    "Pairs",
    "Targets",
    "Raised",
    "RaisedCount",
    "TargetCount",
    "StillOpen",
    "Resolved",
    "Truncated",
    "TenantId",
)


@_attrs_define
class ModelAlertEvaluation:
    """
    Attributes:
        evaluated_utc (datetime.datetime):
        pairs (int):
        targets (list[ModelAlertTarget]):
        raised (list[ModelAlert]):
        raised_count (int):
        target_count (int):
        still_open (int):
        resolved (int):
        truncated (bool):
        tenant_id (None | str | Unset):
    """

    evaluated_utc: datetime.datetime
    pairs: int
    targets: list[ModelAlertTarget]
    raised: list[ModelAlert]
    raised_count: int
    target_count: int
    still_open: int
    resolved: int
    truncated: bool
    tenant_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        evaluated_utc = utc_text(self.evaluated_utc)

        pairs = self.pairs

        targets = []
        for targets_item_data in self.targets:
            targets_item = targets_item_data.to_dict()
            targets.append(targets_item)

        raised = []
        for raised_item_data in self.raised:
            raised_item = raised_item_data.to_dict()
            raised.append(raised_item)

        raised_count = self.raised_count

        target_count = self.target_count

        still_open = self.still_open

        resolved = self.resolved

        truncated = self.truncated

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EvaluatedUtc": evaluated_utc,
                "Pairs": pairs,
                "Targets": targets,
                "Raised": raised,
                "RaisedCount": raised_count,
                "TargetCount": target_count,
                "StillOpen": still_open,
                "Resolved": resolved,
                "Truncated": truncated,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert import ModelAlert  # noqa: PLC0415
        from ..models.model_alert_target import ModelAlertTarget  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        pairs = d.pop("Pairs")

        targets = []
        _targets = d.pop("Targets")
        for targets_item_data in _targets:
            targets_item = ModelAlertTarget.from_dict(targets_item_data)

            targets.append(targets_item)

        raised = []
        _raised = d.pop("Raised")
        for raised_item_data in _raised:
            raised_item = ModelAlert.from_dict(raised_item_data)

            raised.append(raised_item)

        raised_count = d.pop("RaisedCount")

        target_count = d.pop("TargetCount")

        still_open = d.pop("StillOpen")

        resolved = d.pop("Resolved")

        truncated = d.pop("Truncated")

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        model_alert_evaluation = cls(
            evaluated_utc=evaluated_utc,
            pairs=pairs,
            targets=targets,
            raised=raised,
            raised_count=raised_count,
            target_count=target_count,
            still_open=still_open,
            resolved=resolved,
            truncated=truncated,
            tenant_id=tenant_id,
        )

        model_alert_evaluation.additional_properties = d
        return model_alert_evaluation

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
