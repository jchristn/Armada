from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RetentionSettingsInput")

_WIRE_NAMES = camel_names(
    "ConversationArchiveAfterDays",
    "ConversationDeleteAfterDays",
    "JobRetentionDays",
    "ImportBatchRetentionDays",
    "CliPermissionRequestRetentionDays",
    "AgentAuditRetentionDays",
)


@_attrs_define
class RetentionSettingsInput:
    """
    Attributes:
        conversation_archive_after_days (int | Unset):
        conversation_delete_after_days (int | Unset):
        job_retention_days (int | Unset):
        import_batch_retention_days (int | Unset):
        cli_permission_request_retention_days (int | Unset):
        agent_audit_retention_days (int | Unset):
    """

    conversation_archive_after_days: int | Unset = UNSET
    conversation_delete_after_days: int | Unset = UNSET
    job_retention_days: int | Unset = UNSET
    import_batch_retention_days: int | Unset = UNSET
    cli_permission_request_retention_days: int | Unset = UNSET
    agent_audit_retention_days: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        conversation_archive_after_days = self.conversation_archive_after_days

        conversation_delete_after_days = self.conversation_delete_after_days

        job_retention_days = self.job_retention_days

        import_batch_retention_days = self.import_batch_retention_days

        cli_permission_request_retention_days = self.cli_permission_request_retention_days

        agent_audit_retention_days = self.agent_audit_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if conversation_archive_after_days is not UNSET:
            field_dict["ConversationArchiveAfterDays"] = conversation_archive_after_days
        if conversation_delete_after_days is not UNSET:
            field_dict["ConversationDeleteAfterDays"] = conversation_delete_after_days
        if job_retention_days is not UNSET:
            field_dict["JobRetentionDays"] = job_retention_days
        if import_batch_retention_days is not UNSET:
            field_dict["ImportBatchRetentionDays"] = import_batch_retention_days
        if cli_permission_request_retention_days is not UNSET:
            field_dict["CliPermissionRequestRetentionDays"] = cli_permission_request_retention_days
        if agent_audit_retention_days is not UNSET:
            field_dict["AgentAuditRetentionDays"] = agent_audit_retention_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        conversation_archive_after_days = d.pop("ConversationArchiveAfterDays", UNSET)

        conversation_delete_after_days = d.pop("ConversationDeleteAfterDays", UNSET)

        job_retention_days = d.pop("JobRetentionDays", UNSET)

        import_batch_retention_days = d.pop("ImportBatchRetentionDays", UNSET)

        cli_permission_request_retention_days = d.pop("CliPermissionRequestRetentionDays", UNSET)

        agent_audit_retention_days = d.pop("AgentAuditRetentionDays", UNSET)

        retention_settings_input = cls(
            conversation_archive_after_days=conversation_archive_after_days,
            conversation_delete_after_days=conversation_delete_after_days,
            job_retention_days=job_retention_days,
            import_batch_retention_days=import_batch_retention_days,
            cli_permission_request_retention_days=cli_permission_request_retention_days,
            agent_audit_retention_days=agent_audit_retention_days,
        )

        retention_settings_input.additional_properties = d
        return retention_settings_input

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
