from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_chat_metrics import CaptainChatMetrics


T = TypeVar("T", bound="PlanningSessionMessage")

_WIRE_NAMES = camel_names(
    "Id",
    "PlanningSessionId",
    "Role",
    "Sequence",
    "Content",
    "IsSelectedForDispatch",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Metrics",
)


@_attrs_define
class PlanningSessionMessage:
    """
    Attributes:
        id (str):
        planning_session_id (str):
        role (str):
        sequence (int):
        content (str):
        is_selected_for_dispatch (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        metrics (CaptainChatMetrics | None | Unset):
    """

    id: str
    planning_session_id: str
    role: str
    sequence: int
    content: str
    is_selected_for_dispatch: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    metrics: CaptainChatMetrics | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_chat_metrics import CaptainChatMetrics  # noqa: PLC0415

        id = self.id

        planning_session_id = self.planning_session_id

        role = self.role

        sequence = self.sequence

        content = self.content

        is_selected_for_dispatch = self.is_selected_for_dispatch

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        metrics: dict[str, Any] | None | Unset
        if isinstance(self.metrics, Unset):
            metrics = UNSET
        elif isinstance(self.metrics, CaptainChatMetrics):
            metrics = self.metrics.to_dict()
        else:
            metrics = self.metrics

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "PlanningSessionId": planning_session_id,
                "Role": role,
                "Sequence": sequence,
                "Content": content,
                "IsSelectedForDispatch": is_selected_for_dispatch,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if metrics is not UNSET:
            field_dict["Metrics"] = metrics

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_chat_metrics import CaptainChatMetrics  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        planning_session_id = d.pop("PlanningSessionId")

        role = d.pop("Role")

        sequence = d.pop("Sequence")

        content = d.pop("Content")

        is_selected_for_dispatch = d.pop("IsSelectedForDispatch")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_metrics(data: object) -> CaptainChatMetrics | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                metrics_type_0 = CaptainChatMetrics.from_dict(data)

                return metrics_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainChatMetrics | None | Unset, data)

        metrics = _parse_metrics(d.pop("Metrics", UNSET))

        planning_session_message = cls(
            id=id,
            planning_session_id=planning_session_id,
            role=role,
            sequence=sequence,
            content=content,
            is_selected_for_dispatch=is_selected_for_dispatch,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            metrics=metrics,
        )

        planning_session_message.additional_properties = d
        return planning_session_message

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
