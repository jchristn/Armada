from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..models.inbox_severity_enum import InboxSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.cli_permission_request import CliPermissionRequest
    from ..models.model_alert import ModelAlert


T = TypeVar("T", bound="InboxItem")

_WIRE_NAMES = camel_names(
    "Kind",
    "Severity",
    "Title",
    "Detail",
    "Href",
    "EntityType",
    "EntityName",
    "EnvironmentName",
    "DeploymentTitle",
    "EntityId",
    "CliPermission",
    "ModelAlert",
    "ExpiresUtc",
    "TimeoutDecision",
)


@_attrs_define
class InboxItem:
    """
    Attributes:
        kind (str):
        severity (InboxSeverityEnum):
        title (str):
        detail (str):
        href (str):
        entity_type (None | str | Unset):
        entity_name (None | str | Unset):
        environment_name (None | str | Unset):
        deployment_title (None | str | Unset):
        entity_id (None | str | Unset):
        cli_permission (CliPermissionRequest | None | Unset):
        model_alert (ModelAlert | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        timeout_decision (ApprovalTimeoutDecisionEnum | None | Unset):
    """

    kind: str
    severity: InboxSeverityEnum
    title: str
    detail: str
    href: str
    entity_type: None | str | Unset = UNSET
    entity_name: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    deployment_title: None | str | Unset = UNSET
    entity_id: None | str | Unset = UNSET
    cli_permission: CliPermissionRequest | None | Unset = UNSET
    model_alert: ModelAlert | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    timeout_decision: ApprovalTimeoutDecisionEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.model_alert import ModelAlert  # noqa: PLC0415

        kind = self.kind

        severity = self.severity.value

        title = self.title

        detail = self.detail

        href = self.href

        entity_type: None | str | Unset
        if isinstance(self.entity_type, Unset):
            entity_type = UNSET
        else:
            entity_type = self.entity_type

        entity_name: None | str | Unset
        if isinstance(self.entity_name, Unset):
            entity_name = UNSET
        else:
            entity_name = self.entity_name

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        deployment_title: None | str | Unset
        if isinstance(self.deployment_title, Unset):
            deployment_title = UNSET
        else:
            deployment_title = self.deployment_title

        entity_id: None | str | Unset
        if isinstance(self.entity_id, Unset):
            entity_id = UNSET
        else:
            entity_id = self.entity_id

        cli_permission: dict[str, Any] | None | Unset
        if isinstance(self.cli_permission, Unset):
            cli_permission = UNSET
        elif isinstance(self.cli_permission, CliPermissionRequest):
            cli_permission = self.cli_permission.to_dict()
        else:
            cli_permission = self.cli_permission

        model_alert: dict[str, Any] | None | Unset
        if isinstance(self.model_alert, Unset):
            model_alert = UNSET
        elif isinstance(self.model_alert, ModelAlert):
            model_alert = self.model_alert.to_dict()
        else:
            model_alert = self.model_alert

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        timeout_decision: None | str | Unset
        if isinstance(self.timeout_decision, Unset):
            timeout_decision = UNSET
        elif isinstance(self.timeout_decision, ApprovalTimeoutDecisionEnum):
            timeout_decision = self.timeout_decision.value
        else:
            timeout_decision = self.timeout_decision

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Severity": severity,
                "Title": title,
                "Detail": detail,
                "Href": href,
            }
        )
        if entity_type is not UNSET:
            field_dict["EntityType"] = entity_type
        if entity_name is not UNSET:
            field_dict["EntityName"] = entity_name
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if deployment_title is not UNSET:
            field_dict["DeploymentTitle"] = deployment_title
        if entity_id is not UNSET:
            field_dict["EntityId"] = entity_id
        if cli_permission is not UNSET:
            field_dict["CliPermission"] = cli_permission
        if model_alert is not UNSET:
            field_dict["ModelAlert"] = model_alert
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if timeout_decision is not UNSET:
            field_dict["TimeoutDecision"] = timeout_decision

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.model_alert import ModelAlert  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = d.pop("Kind")

        severity = InboxSeverityEnum(d.pop("Severity"))

        title = d.pop("Title")

        detail = d.pop("Detail")

        href = d.pop("Href")

        def _parse_entity_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_type = _parse_entity_type(d.pop("EntityType", UNSET))

        def _parse_entity_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_name = _parse_entity_name(d.pop("EntityName", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_deployment_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_title = _parse_deployment_title(d.pop("DeploymentTitle", UNSET))

        def _parse_entity_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_id = _parse_entity_id(d.pop("EntityId", UNSET))

        def _parse_cli_permission(data: object) -> CliPermissionRequest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cli_permission_type_0 = CliPermissionRequest.from_dict(data)

                return cli_permission_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionRequest | None | Unset, data)

        cli_permission = _parse_cli_permission(d.pop("CliPermission", UNSET))

        def _parse_model_alert(data: object) -> ModelAlert | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                model_alert_type_0 = ModelAlert.from_dict(data)

                return model_alert_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelAlert | None | Unset, data)

        model_alert = _parse_model_alert(d.pop("ModelAlert", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        def _parse_timeout_decision(data: object) -> ApprovalTimeoutDecisionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                timeout_decision_type_0 = ApprovalTimeoutDecisionEnum(data)

                return timeout_decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ApprovalTimeoutDecisionEnum | None | Unset, data)

        timeout_decision = _parse_timeout_decision(d.pop("TimeoutDecision", UNSET))

        inbox_item = cls(
            kind=kind,
            severity=severity,
            title=title,
            detail=detail,
            href=href,
            entity_type=entity_type,
            entity_name=entity_name,
            environment_name=environment_name,
            deployment_title=deployment_title,
            entity_id=entity_id,
            cli_permission=cli_permission,
            model_alert=model_alert,
            expires_utc=expires_utc,
            timeout_decision=timeout_decision,
        )

        inbox_item.additional_properties = d
        return inbox_item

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
